using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

using TT.Domain.Utilities;
namespace TT.Persistence.Services
{
    public interface IDatabaseMigrationService
    {
        Task InitializeAsync();
    }

    public class DatabaseMigrationService : IDatabaseMigrationService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseMigrationService> _logger;

        public DatabaseMigrationService(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<DatabaseMigrationService> logger)
        {
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

            try
            {
                _logger.LogInformation("Veritabanı migration işlemleri başlatılıyor...");
                
                // Retry logic for DB connection (especially for Docker)
                int retryCount = 0;
                while (retryCount < 5)
                {
                    try
                    {
                        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));
                        await context.Database.MigrateAsync();
                        break;
                    }
                    catch (Exception ex)
                    {
                        retryCount++;
                        _logger.LogWarning($"Veritabanına bağlanılamadı, tekrar deneniyor ({retryCount}/5)... Hata: {ex.Message}");
                        await Task.Delay(5000 * retryCount);
                        if (retryCount == 5) throw;
                    }
                }

                _logger.LogInformation("Migration tamamlandı. Rol kontrolü yapılıyor...");

                // Seed Roles
                string[] roles = { RoleConstants.SuperAdmin, RoleConstants.Admin, "Teknisyen", "Kasiyer" };
                foreach (var roleName in roles)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        await roleManager.CreateAsync(new ApplicationRole
                        {
                            Name = roleName,
                            CreatedDate = TTDateTime.Now,
                            Status = DataStatus.Inserted
                        });
                        _logger.LogInformation($"Rol oluşturuldu: {roleName}");
                    }
                }

                // Seed SuperAdmin
                var adminEmail = _configuration["SuperAdmin:Email"] ?? throw new InvalidOperationException("SuperAdmin:Email is not configured.");
                var adminPassword = _configuration["SuperAdmin:Password"] ?? throw new InvalidOperationException("SuperAdmin:Password is not configured.");

                // One-time: Migrate old admin email to new one
                var oldAdmin = await userManager.FindByEmailAsync("admin@old-domain.com");
                if (oldAdmin != null && adminEmail == "admin@yourdomain.com")
                {
                    oldAdmin.Email = adminEmail;
                    oldAdmin.NormalizedEmail = adminEmail.ToUpperInvariant();
                    oldAdmin.UserName = adminEmail;
                    oldAdmin.NormalizedUserName = adminEmail.ToUpperInvariant();
                    await userManager.UpdateAsync(oldAdmin);
                    _logger.LogInformation("SuperAdmin email güncellendi: admin@old-domain.com -> admin@yourdomain.com");
                }

                var adminUser = await userManager.FindByEmailAsync(adminEmail);
                if (adminUser == null)
                {
                    adminUser = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        FullName = "Süper Yönetici",
                        TenantId = null, // Global SuperAdmin
                        EmailConfirmed = true,
                        CreatedDate = TTDateTime.Now,
                        Status = DataStatus.Inserted
                    };

                    var result = await userManager.CreateAsync(adminUser, adminPassword);
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(adminUser, RoleConstants.SuperAdmin);
                        _logger.LogInformation("Varsayılan Süper Admin kullanıcısı oluşturuldu.");
                    }
                    else
                    {
                        _logger.LogError("Süper Admin oluşturulurken hata: " + string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }

                // Ensure Trial plan definition exists (needed for Register page TrialDays)
                await EnsureTrialPlanExistsAsync(context);

                // One-time: Rename "TelefonPark Pro" -> "TelefonHub Pro" in existing DB
                // One-time: Rename legacy DisplayNames to new plan names
                var ekipPlan = await context.Set<SubscriptionPlanDefinition>()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(p => p.PlanType == SubscriptionPlan.Ekip && (p.DisplayName == "TelefonPark Pro" || p.DisplayName == "TelefonHub Pro"));
                if (ekipPlan != null)
                {
                    ekipPlan.DisplayName = "Ekip";
                    ekipPlan.Name = "Ekip";
                    await context.SaveChangesAsync();
                    _logger.LogInformation("Plan DisplayName güncellendi -> Ekip");
                }

                // --- One-time backfill: mark existing tenants as already seeded ---
                // This ensures tenants that were seeded before the TenantSeedHistory table
                // existed are NOT re-seeded (zero data loss for existing tenants).
                await BackfillSeedHistoryForExistingTenantsAsync(context);

                // One-time: Fix corrupted Turkish city names in Tenants and MarketListings
                await FixCorruptedTurkishCityNamesAsync(context);

                // Seed only tenants that have no seed history (newly created tenants)
                _logger.LogInformation("Bayi özelinde seed kontrolü başlatılıyor...");
                var tenantsList = await context.Tenants.IgnoreQueryFilters().ToListAsync();
                foreach (var tenant in tenantsList)
                {
                    using (var tenantScope = _serviceProvider.CreateScope())
                    {
                        try
                        {
                            var seedService = tenantScope.ServiceProvider.GetRequiredService<ITenantSeedService>();
                            await seedService.SeedDataForTenantAsync(tenant.Id);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Bayi {TenantId} için seed işlemi başarısız oldu.", tenant.Id);
                        }
                    }
                }
                _logger.LogInformation("Seed kontrolü tamamlandı.");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Veritabanı başlatma sırasında kritik hata oluştu.");
                throw;
            }
        }

        /// <summary>
        /// One-time: Fix corrupted Turkish city names where İ (U+0130) was stored as
        /// the Unicode replacement character U+FFFD (NCHAR 65533).
        /// Uses pure T-SQL NCHAR() so the fix is encoding-safe regardless of .cs file encoding.
        /// </summary>
        private async Task FixCorruptedTurkishCityNamesAsync(AppDbContext context)
        {
            try
            {
                // Quick check — any row with the replacement char?
                bool hasCorrupted = await context.Database
                    .SqlQueryRaw<int>(
                        "SELECT CASE WHEN EXISTS(" +
                        "SELECT 1 FROM Tenants WHERE City LIKE N'%' + NCHAR(65533) + N'%' " +
                        "UNION ALL " +
                        "SELECT 1 FROM MarketListings WHERE City LIKE N'%' + NCHAR(65533) + N'%'" +
                        ") THEN 1 ELSE 0 END AS [Value]")
                    .AnyAsync(v => v == 1);

                if (!hasCorrupted)
                    return;

                _logger.LogInformation("Bozuk Türkçe şehir adları tespit edildi, düzeltiliyor...");

                // NCHAR(304) = İ (Latin capital I with dot above, U+0130)
                // Replace the replacement character with İ in City columns
                string[] tables = { "Tenants", "MarketListings" };
                foreach (var table in tables)
                {
                    // City: replace U+FFFD with İ
                    await context.Database.ExecuteSqlRawAsync(
                        $"UPDATE [{table}] SET City = REPLACE(City, NCHAR(65533), NCHAR(304)) " +
                        $"WHERE City LIKE N'%' + NCHAR(65533) + N'%'");

                    // District: replace U+FFFD with İ
                    await context.Database.ExecuteSqlRawAsync(
                        $"UPDATE [{table}] SET District = REPLACE(District, NCHAR(65533), NCHAR(304)) " +
                        $"WHERE District LIKE N'%' + NCHAR(65533) + N'%'");
                }

                _logger.LogInformation("Bozuk şehir adları düzeltildi.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Şehir adı düzeltme işlemi sırasında hata oluştu (kritik değil).");
            }
        }

        private async Task EnsureTrialPlanExistsAsync(AppDbContext context)
        {
            bool trialExists = await context.SubscriptionPlanDefinitions
                .AnyAsync(p => p.PlanType == SubscriptionPlan.Trial);

            if (!trialExists)
            {
                context.SubscriptionPlanDefinitions.Add(new SubscriptionPlanDefinition
                {
                    PlanType = SubscriptionPlan.Trial,
                    Name = "Trial",
                    DisplayName = "Deneme",
                    MonthlyPrice = 0m,
                    YearlyPrice = 0m,
                    TrialDays = 3,
                    MaxUsers = 0,
                    MaxCustomers = 0,
                    MaxRepairs = 0,
                    MaxDevices = 0,
                    HasReports = true,
                    HasDetailedReports = true,
                    HasExpenseManagement = true,
                    HasStaffRoles = true,
                    HasStaffGoals = true,
                    PrioritySupport = false,
                    MaxBarcodeLabels = 0,
                    MaxSMS = 0,
                    MaxPDFCatalogs = 0,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                });
                await context.SaveChangesAsync();
                _logger.LogInformation("Trial plan tanımı oluşturuldu.");
            }
        }

        /// <summary>
        /// One-time backfill: For every existing tenant that already has seed data
        /// (DeviceBrands, AccessoryCategories, PartCategories) but no TenantSeedHistory rows,
        /// insert history records so the seed steps are never re-run.
        /// This runs only once — subsequent startups find the rows already present and skip.
        /// </summary>
        private async Task BackfillSeedHistoryForExistingTenantsAsync(AppDbContext context)
        {
            string[] seedStepNames = new[]
            {
                "DeviceBrandsAndModels_v1",
                "AccessoryCategories_v1",
                "PartCategories_v1"
            };

            // Get tenant IDs that already have at least one seed history entry
            var tenantsWithHistory = (await context.TenantSeedHistories
                .Select(h => h.TenantId)
                .Distinct()
                .ToListAsync())
                .ToHashSet();

            // Get all tenant IDs that have any seed data (brands, accessory categories, or part categories)
            var tenantsWithBrands = await context.DeviceBrands
                .IgnoreQueryFilters()
                .Select(b => b.TenantId)
                .Distinct()
                .ToListAsync();

            var tenantsWithAccessoryCategories = await context.AccessoryCategories
                .IgnoreQueryFilters()
                .Select(c => c.TenantId)
                .Distinct()
                .ToListAsync();

            var tenantsWithPartCategories = await context.PartCategories
                .IgnoreQueryFilters()
                .Select(c => c.TenantId)
                .Distinct()
                .ToListAsync();

            // Union of all tenants that have any existing seed data
            var tenantsWithExistingData = tenantsWithBrands
                .Union(tenantsWithAccessoryCategories)
                .Union(tenantsWithPartCategories)
                .ToHashSet();

            var now = DateTime.UtcNow;
            int backfilledCount = 0;

            foreach (var tenantId in tenantsWithExistingData)
            {
                if (tenantsWithHistory.Contains(tenantId))
                    continue; // Already has history, skip

                // This tenant has seed data but no history — backfill all steps
                foreach (var seedName in seedStepNames)
                {
                    context.TenantSeedHistories.Add(new TenantSeedHistory
                    {
                        TenantId = tenantId,
                        SeedName = seedName,
                        AppliedOnUtc = now
                    });
                }
                backfilledCount++;
            }

            if (backfilledCount > 0)
            {
                await context.SaveChangesAsync();
                _logger.LogInformation("Seed geçmişi {Count} mevcut bayi için dolduruldu (backfill).", backfilledCount);
            }
        }
    }
}

using System.Reflection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Persistence.ContextClasses
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>, IDataProtectionKeyContext
    {
        private readonly ITenantResolver _tenantResolver;

        public AppDbContext(DbContextOptions<AppDbContext> options, ITenantResolver tenantResolver) : base(options)
        {
            _tenantResolver = tenantResolver;
        }

        private int CurrentTenantId => _tenantResolver?.GetCurrentTenantId() ?? 0;

        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Repair> Repairs { get; set; }
        public DbSet<RepairItem> RepairItems { get; set; }
        public DbSet<Part> Parts { get; set; }
        public DbSet<PartCategory> PartCategories { get; set; }
        public DbSet<DeviceBrand> DeviceBrands { get; set; }
        public DbSet<DeviceModel> DeviceModels { get; set; }
        public DbSet<Device> Devices { get; set; }
        public DbSet<Accessory> Accessories { get; set; }
        public DbSet<AccessoryCategory> AccessoryCategories { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationRead> NotificationReads { get; set; }
        public DbSet<SubscriptionRenewalRequest> SubscriptionRenewalRequests { get; set; }
        public DbSet<SmsPackageRequest> SmsPackageRequests { get; set; }
        public DbSet<BarcodeSequence> BarcodeSequences { get; set; }
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseItem> PurchaseItems { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleItem> SaleItems { get; set; }
        public DbSet<SubscriptionPlanDefinition> SubscriptionPlanDefinitions { get; set; }
        public DbSet<TenantFeedback> TenantFeedbacks { get; set; }
        public DbSet<DistributedLock> DistributedLocks { get; set; }
        public DbSet<PromoCode> PromoCodes { get; set; }
        public DbSet<PromoCodeUsage> PromoCodeUsages { get; set; }
        public DbSet<TenantSeedHistory> TenantSeedHistories { get; set; }
        public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs { get; set; }
        public DbSet<StaffNumber> StaffNumbers { get; set; }
        public DbSet<MonthlyTarget> MonthlyTargets { get; set; }
        public DbSet<SaleStaffAssignment> SaleStaffAssignments { get; set; }
        public DbSet<QuickSaleAccessory> QuickSaleAccessories { get; set; }
        public DbSet<WasteRecord> WasteRecords { get; set; }
        public DbSet<SaleDraft> SaleDrafts { get; set; }
        public DbSet<TenantOwner> TenantOwners { get; set; }
        public DbSet<MarketListing> MarketListings { get; set; }
        public DbSet<TodoItem> TodoItems { get; set; }
        public DbSet<PushSubscription> PushSubscriptions { get; set; }
        public DbSet<SupportConversation> SupportConversations { get; set; }
        public DbSet<SupportMessage> SupportMessages { get; set; }

        private void SetCombinedQueryFilter<TEntity>(ModelBuilder builder) where TEntity : class, ITenantEntity, IEntity
        {
            builder.Entity<TEntity>().HasQueryFilter(e => (CurrentTenantId == 0 || e.TenantId == CurrentTenantId) && e.Status != DataStatus.Passive);
        }

        private void SetTenantOnlyQueryFilter<TEntity>(ModelBuilder builder) where TEntity : class, ITenantEntity
        {
            builder.Entity<TEntity>().HasQueryFilter(e => CurrentTenantId == 0 || e.TenantId == CurrentTenantId);
        }

        private void SetSoftDeleteOnlyQueryFilter<TEntity>(ModelBuilder builder) where TEntity : class, IEntity
        {
            builder.Entity<TEntity>().HasQueryFilter(e => e.Status != DataStatus.Passive);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyTenantInfo();
            return base.SaveChangesAsync(cancellationToken);
        }

        public override int SaveChanges()
        {
            ApplyTenantInfo();
            return base.SaveChanges();
        }

        private void ApplyTenantInfo()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is ITenantEntity && (e.State == EntityState.Added || e.State == EntityState.Modified));

            int currentTenantId = CurrentTenantId;

            foreach (var entry in entries)
            {
                var tenantEntity = (ITenantEntity)entry.Entity;

                if (entry.State == EntityState.Added)
                {
                    // Eğer TenantId atanmamışsa veya 0 ise, mevcut kiracıyı ata
                    if (tenantEntity.TenantId <= 0)
                    {
                        tenantEntity.TenantId = currentTenantId;
                    }
                    
                    // SuperAdmin değilse (currentTenantId != 0), verinin sadece kendi kiracısına ait olduğunu doğrula
                    if (currentTenantId != 0 && tenantEntity.TenantId != currentTenantId)
                    {
                        throw new UnauthorizedAccessException("Başka bir kiracıya ait veri oluşturulamaz!");
                    }
                }
                else if (entry.State == EntityState.Modified)
                {
                    // SuperAdmin değilse, başkasına ait veriyi güncellemeyi engelle (IDOR koruması)
                    if (currentTenantId != 0 && tenantEntity.TenantId != currentTenantId)
                    {
                        throw new UnauthorizedAccessException("Başka bir kiracıya ait veri üzerinde işlem yapılamaz!");
                    }
                }
            }
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            var entityTypes = builder.Model.GetEntityTypes();

            foreach (var entityType in entityTypes)
            {
                var clrType = entityType.ClrType;
                bool isTenant = typeof(ITenantEntity).IsAssignableFrom(clrType);
                bool isSoftDelete = typeof(IEntity).IsAssignableFrom(clrType);

                if (isTenant && isSoftDelete)
                {
                    // Her iki interface'i de uygulayan entity'ler için TEK BİRLEŞİK filtre
                    // EF Core'da HasQueryFilter iki kez çağrılırsa ikincisi birincisini ezer!
                    var method = typeof(AppDbContext)
                        .GetMethod(nameof(SetCombinedQueryFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                        .MakeGenericMethod(clrType);
                    method.Invoke(this, new object[] { builder });
                }
                else if (isTenant)
                {
                    var method = typeof(AppDbContext)
                        .GetMethod(nameof(SetTenantOnlyQueryFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                        .MakeGenericMethod(clrType);
                    method.Invoke(this, new object[] { builder });
                }
                else if (isSoftDelete)
                {
                    var method = typeof(AppDbContext)
                        .GetMethod(nameof(SetSoftDeleteOnlyQueryFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                        .MakeGenericMethod(clrType);
                    method.Invoke(this, new object[] { builder });
                }
            }

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.FullName).IsRequired().HasMaxLength(100);
                entity.HasQueryFilter(u => (CurrentTenantId == 0 || u.TenantId == CurrentTenantId) && u.Status != DataStatus.Passive);

                entity.HasOne(x => x.TenantOwner)
                    .WithOne()
                    .HasForeignKey<ApplicationUser>(x => x.TenantOwnerId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Tenant;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace TT.Persistence.Services
{
    public class SuperAdminService : ISuperAdminService
    {
        private readonly ISuperAdminRepository _repository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ILogger<SuperAdminService> _logger;
        private readonly IConfiguration _configuration;
        private readonly ISubscriptionService _subscriptionService;
        private readonly IAutoNotificationService _autoNotification;

        public SuperAdminService(
            ISuperAdminRepository repository,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ILogger<SuperAdminService> logger,
            IConfiguration configuration,
            ISubscriptionService subscriptionService,
            IAutoNotificationService autoNotification)
        {
            _repository = repository;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
            _configuration = configuration;
            _subscriptionService = subscriptionService;
            _autoNotification = autoNotification;
        }

        public async Task SeedSuperAdminAsync()
        {
            string? email = _configuration["SuperAdmin:Email"];
            string? password = _configuration["SuperAdmin:Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("SuperAdmin seed: skipped � SuperAdmin:Email or SuperAdmin:Password is not configured");
                return;
            }

            bool roleExists = await _roleManager.RoleExistsAsync(RoleConstants.SuperAdmin);
            ApplicationUser? existingUser = await _userManager.FindByEmailAsync(email);

            if (roleExists && existingUser != null && await _userManager.IsInRoleAsync(existingUser, RoleConstants.SuperAdmin))
            {
                _logger.LogInformation("SuperAdmin seed: skipped � SuperAdmin user already exists");
                return;
            }

            _logger.LogInformation("SuperAdmin seed: starting");

            if (!roleExists)
            {
                IdentityResult roleResult = await _roleManager.CreateAsync(new ApplicationRole
                {
                    Name = RoleConstants.SuperAdmin,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                });
                _logger.LogInformation("SuperAdmin seed: role created � Succeeded={Succeeded}", roleResult.Succeeded);
            }

            if (existingUser != null)
            {
                _logger.LogInformation("SuperAdmin seed: existing user found Id={Id} TenantId={TenantId} EmailConfirmed={EmailConfirmed} LockoutEnd={LockoutEnd}",
                    existingUser.Id, existingUser.TenantId, existingUser.EmailConfirmed, existingUser.LockoutEnd);

                existingUser.FullName = "Super Admin";
                existingUser.UserName = email;
                existingUser.EmailConfirmed = true;
                existingUser.TenantId = null;
                existingUser.LockoutEnd = null;
                existingUser.LockoutEnabled = false;
                existingUser.AccessFailedCount = 0;
                existingUser.Status = DataStatus.Updated;
                existingUser.UpdatedDate = DateTime.UtcNow;

                IdentityResult updateResult = await _userManager.UpdateAsync(existingUser);
                _logger.LogInformation("SuperAdmin seed: updated existing user � Succeeded={Succeeded}", updateResult.Succeeded);

                if (!updateResult.Succeeded)
                {
                    foreach (IdentityError error in updateResult.Errors)
                        _logger.LogError("SuperAdmin seed: update error � {Code}: {Description}", error.Code, error.Description);
                    return;
                }

                string token = await _userManager.GeneratePasswordResetTokenAsync(existingUser);
                IdentityResult resetResult = await _userManager.ResetPasswordAsync(existingUser, token, password);
                _logger.LogInformation("SuperAdmin seed: password reset � Succeeded={Succeeded}", resetResult.Succeeded);

                if (!await _userManager.IsInRoleAsync(existingUser, RoleConstants.SuperAdmin))
                {
                    IdentityResult roleAssign = await _userManager.AddToRoleAsync(existingUser, RoleConstants.SuperAdmin);
                    _logger.LogInformation("SuperAdmin seed: role assigned � Succeeded={Succeeded}", roleAssign.Succeeded);
                }
            }
            else
            {
                ApplicationUser superAdmin = new ApplicationUser
                {
                    FullName = "Super Admin",
                    Email = email,
                    UserName = email,
                    EmailConfirmed = true,
                    TenantId = null,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };

                IdentityResult createResult = await _userManager.CreateAsync(superAdmin, password);
                _logger.LogInformation("SuperAdmin seed: create user � Succeeded={Succeeded}", createResult.Succeeded);

                if (!createResult.Succeeded)
                {
                    foreach (IdentityError error in createResult.Errors)
                        _logger.LogError("SuperAdmin seed: create error � {Code}: {Description}", error.Code, error.Description);
                    return;
                }

                IdentityResult roleAssign = await _userManager.AddToRoleAsync(superAdmin, RoleConstants.SuperAdmin);
                _logger.LogInformation("SuperAdmin seed: role assigned � Succeeded={Succeeded}", roleAssign.Succeeded);
            }
        }

        public async Task<SuperAdminDashboardDto> GetDashboardAsync()
        {
            DateTime now = DateTime.UtcNow;

            int totalTenants = await _repository.CountAllTenantsAsync();
            int activeSubscriptions = await _repository.CountActiveSubscriptionsAsync(now);
            int trialUsers = await _repository.CountTrialUsersAsync(now);
            int expiredTrials = await _repository.CountExpiredTrialsAsync(now);
            int pendingRenewalRequests = await _repository.CountPendingRenewalRequestsAsync();

            // Tenant growth - last 6 months
            List<string> labels = new List<string>();
            List<int> counts = new List<int>();
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 5; i >= 0; i--)
            {
                DateTime monthStart = thisMonthStart.AddMonths(-i);
                DateTime monthEnd = monthStart.AddMonths(1);
                labels.Add(monthStart.ToString("MMM yyyy"));
                counts.Add(await _repository.CountTenantsCreatedInRangeAsync(monthStart, monthEnd));
            }

            int chartExpired = await _repository.CountAllExpiredTenantsAsync(now);

            // Recent tenants
            List<RecentTenantResult> recentTenantResults = await _repository.GetRecentTenantsAsync(10, now);
            List<RecentTenantDto> recentTenants = recentTenantResults.Select(r => new RecentTenantDto
            {
                Id = r.Id,
                CompanyName = r.CompanyName,
                Email = r.Email,
                RegistrationDate = r.RegistrationDate,
                Status = r.Status
            }).ToList();

            // Expiring trials (next 7 days)
            DateTime sevenDaysFromNow = now.AddDays(7);
            List<ExpiringTrialResult> expiringTrialResults = await _repository.GetExpiringTrialsAsync(now, sevenDaysFromNow);
            List<ExpiringTrialDto> expiringTrials = expiringTrialResults.Select(r => new ExpiringTrialDto
            {
                Id = r.Id,
                CompanyName = r.CompanyName,
                Email = r.Email,
                TrialEndDate = r.TrialEndDate,
                DaysRemaining = r.DaysRemaining
            }).ToList();

            return new SuperAdminDashboardDto
            {
                TotalTenants = totalTenants,
                ActiveSubscriptions = activeSubscriptions,
                TrialUsers = trialUsers,
                ExpiredTrials = expiredTrials,
                PendingRenewalRequests = pendingRenewalRequests,
                TenantGrowthLabels = labels,
                TenantGrowthCounts = counts,
                ChartActiveSubscriptions = activeSubscriptions,
                ChartInTrial = trialUsers,
                ChartExpired = chartExpired,
                RecentTenants = recentTenants,
                ExpiringTrials = expiringTrials
            };
        }

        public async Task<TenantGrowthChartDto> GetTenantGrowthDataAsync(string period)
        {
            DateTime now = DateTime.UtcNow;
            List<DateTime> tenants = await _repository.GetTenantCreatedDatesAsync();

            List<string> labels = new List<string>();
            List<int> counts = new List<int>();

            switch (period)
            {
                case "daily":
                    for (int i = 6; i >= 0; i--)
                    {
                        DateTime day = now.Date.AddDays(-i);
                        DateTime dayEnd = day.AddDays(1);
                        labels.Add(day.ToString("dd MMM"));
                        counts.Add(tenants.Count(d => d >= day && d < dayEnd));
                    }
                    break;

                case "weekly":
                    for (int i = 7; i >= 0; i--)
                    {
                        DateTime weekStart = now.Date.AddDays(-(int)now.DayOfWeek - (i * 7));
                        DateTime weekEnd = weekStart.AddDays(7);
                        labels.Add(weekStart.ToString("dd MMM"));
                        counts.Add(tenants.Count(d => d >= weekStart && d < weekEnd));
                    }
                    break;

                case "yearly":
                    for (int i = 4; i >= 0; i--)
                    {
                        DateTime yearStart = new DateTime(now.Year - i, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        DateTime yearEnd = yearStart.AddYears(1);
                        labels.Add(yearStart.ToString("yyyy"));
                        counts.Add(tenants.Count(d => d >= yearStart && d < yearEnd));
                    }
                    break;

                default: // monthly
                    DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                    for (int i = 5; i >= 0; i--)
                    {
                        DateTime monthStart = thisMonthStart.AddMonths(-i);
                        DateTime monthEnd = monthStart.AddMonths(1);
                        labels.Add(monthStart.ToString("MMM yyyy"));
                        counts.Add(tenants.Count(d => d >= monthStart && d < monthEnd));
                    }
                    break;
            }

            return new TenantGrowthChartDto { Labels = labels, Counts = counts };
        }

        public async Task<IEnumerable<TenantReadDto>> GetAllTenantsAsync()
        {
            List<Tenant> tenants = await _repository.GetAllTenantsOrderedByCreatedDateAsync();
            var tenantIds = tenants.Select(t => t.Id).ToList();
            var promoCodes = await _repository.GetLatestPromoCodesForTenantsAsync(tenantIds);

            List<TenantReadDto> result = new List<TenantReadDto>();
            foreach (Tenant t in tenants)
            {
                promoCodes.TryGetValue(t.Id, out var promoCode);
                result.Add(new TenantReadDto
                {
                    Id = t.Id,
                    CompanyName = t.CompanyName,
                    Phone = t.Phone,
                    Email = t.Email,
                    Address = t.Address,
                    Plan = t.Plan,
                    TrialStartDate = t.TrialStartDate,
                    TrialEndDate = t.TrialEndDate,
                    SubscriptionStartDate = t.SubscriptionStartDate,
                    SubscriptionEndDate = t.SubscriptionEndDate,
                    AppliedPromoCode = promoCode,
                    IsPassive = t.Status == DataStatus.Passive
                });
            }

            return result;
        }

        public async Task<SuperAdminTenantDetailsDto?> GetTenantDetailsAsync(int tenantId)
        {
            DateTime now = DateTime.UtcNow;
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);

            if (tenant == null) return null;

            return new SuperAdminTenantDetailsDto
            {
                Id = tenant.Id,
                CompanyName = tenant.CompanyName,
                Phone = tenant.Phone,
                Email = tenant.Email,
                Address = tenant.Address,
                PlanName = tenant.Plan.ToString(),
                BillingPeriod = tenant.BillingPeriod,
                TrialStartDate = tenant.TrialStartDate,
                TrialEndDate = tenant.TrialEndDate,
                SubscriptionStartDate = tenant.SubscriptionStartDate,
                SubscriptionEndDate = tenant.SubscriptionEndDate,
                Status = GetTenantStatus(tenant, now),
                CreatedDate = tenant.CreatedDate,
                HasSmsPackage = tenant.HasSmsPackage,
                SmsIncludedInPlan = tenant.SmsIncludedInPlan,
                SmsPackageStartDate = tenant.SmsPackageStartDate,
                SmsPackageEndDate = tenant.SmsPackageEndDate
            };
        }

        public async Task UpdateSubscriptionEndDateAsync(int tenantId, DateTime endDate)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            tenant.SubscriptionEndDate = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            tenant.UpdatedDate = DateTime.UtcNow;
            tenant.Status = DataStatus.Updated;
            await _repository.SaveChangesAsync();
        }

        public async Task UpdateTrialEndDateAsync(int tenantId, DateTime endDate)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            tenant.TrialEndDate = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            tenant.UpdatedDate = DateTime.UtcNow;
            tenant.Status = DataStatus.Updated;
            await _repository.SaveChangesAsync();
        }

        public async Task AssignManualSubscriptionAsync(int tenantId, SubscriptionPlan plan, BillingPeriod billingPeriod, DateTime endDate)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            // If tenant is on trial, end the trial immediately
            if (tenant.Plan == SubscriptionPlan.Trial && tenant.TrialEndDate > DateTime.UtcNow)
            {
                tenant.TrialEndDate = DateTime.UtcNow;
            }

            tenant.SubscriptionStartDate = DateTime.UtcNow;
            tenant.SubscriptionEndDate = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            tenant.BillingPeriod = billingPeriod;
            tenant.UpdatedDate = DateTime.UtcNow;
            tenant.Status = DataStatus.Updated;

            await _repository.SaveChangesAsync();

            // Apply plan limits and feature flags
            await _subscriptionService.ApplyPlanLimitsToTenantAsync(tenantId, plan);
        }

        public async Task AssignSmsPackageAsync(int tenantId, DateTime endDate)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            tenant.HasSmsPackage = true;
            tenant.SmsPackageStartDate = DateTime.UtcNow;
            tenant.SmsPackageEndDate = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);
            tenant.UpdatedDate = DateTime.UtcNow;
            tenant.Status = DataStatus.Updated;

            // Activate SMS quota from plan definition
            SubscriptionPlanDefinition? planDef = await _subscriptionService.GetPlanDefinitionAsync(tenant.Plan);

            if (planDef != null)
            {
                tenant.MaxSMS = planDef.MaxSMS ?? 250;
                tenant.SmsPerBranch = planDef.SmsPerBranch;
            }
            else
            {
                tenant.MaxSMS = 250;
            }

            await _repository.SaveChangesAsync();

            // Auto-notification: SMS paketi aktiflestirildi bildirimi
            await _autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                "SMS Paketi Aktifle\u015ftirildi",
                "SMS paketiniz ba\u015far\u0131yla aktifle\u015ftirildi. Art\u0131k m\u00fc\u015fterilerinize SMS g\u00f6nderebilirsiniz.",
                NotificationType.Success,
                "/Subscription/SmsPackage");
        }

        public async Task SuspendTenantAsync(int tenantId)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            tenant.Status = DataStatus.Passive;
            tenant.PassiveDate = DateTime.UtcNow;
            await _repository.SaveChangesAsync();
        }

        public async Task ActivateTenantAsync(int tenantId)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            tenant.Status = DataStatus.Updated;
            tenant.UpdatedDate = DateTime.UtcNow;
            tenant.PassiveDate = null;
            await _repository.SaveChangesAsync();
        }

        public async Task DeleteTenantAsync(int tenantId)
        {
            Tenant? tenant = await _repository.GetTenantByIdUnfilteredAsync(tenantId);
            if (tenant == null) return;

            _logger.LogInformation("Deleting tenant {TenantId} - {CompanyName}", tenantId, tenant.CompanyName);

            // 1. Delete all operational data
            await _repository.DeleteAllTenantDataAsync(tenantId);

            // 2. Delete all users associated with the tenant
            var users = _userManager.Users.IgnoreQueryFilters().Where(u => u.TenantId == tenantId).ToList();
            foreach (var user in users)
            {
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    _logger.LogError("Failed to delete user {UserId} during tenant deletion: {Errors}", user.Id, string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }

            // 3. Delete the tenant itself
            _repository.RemoveTenant(tenant);

            await _repository.SaveChangesAsync();
        }

        public async Task<AdminReportsDto> GetReportsAsync(DateTime? startDate, DateTime? endDate)
        {
            DateTime now = DateTime.UtcNow;
            DateTime start = startDate ?? new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            DateTime end = endDate ?? now;

            // Ensure UTC kind
            start = DateTime.SpecifyKind(start, DateTimeKind.Utc);
            end = DateTime.SpecifyKind(end.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

            List<SubscriptionPlanDefinition> planDefs = await _repository.GetAllPlanDefinitionsAsync();

            // ?? Revenue ?????????????????????????????????????????
            List<SubscriptionRenewalRequest> periodRequests = await _repository.GetApprovedRenewalRequestsWithTenantAsync(start, end);
            Dictionary<string, decimal> promoDiscounts = await _repository.GetPromoCodeDiscountPercentsAsync();

            decimal CalculateAmount(SubscriptionRenewalRequest r)
            {
                SubscriptionPlanDefinition? def = planDefs.FirstOrDefault(p => p.Name == r.SelectedPlan);
                if (def == null) return 0;
                decimal basePrice = r.BillingPeriod == BillingPeriod.Annual ? def.YearlyPrice : def.MonthlyPrice;
                if (!string.IsNullOrEmpty(r.AppliedPromoCode) && promoDiscounts.TryGetValue(r.AppliedPromoCode, out decimal discountPercent))
                {
                    basePrice -= basePrice * discountPercent / 100m;
                }
                return Math.Max(basePrice, 0);
            }

            decimal totalRevenue = periodRequests.Sum(r => CalculateAmount(r));

            // Monthly revenue chart
            List<string> revenueLabels = new List<string>();
            List<decimal> revenueValues = new List<decimal>();
            int monthSpan = ((end.Year - start.Year) * 12) + end.Month - start.Month + 1;
            if (monthSpan > 24) monthSpan = 24;

            // Load all approved requests in the chart range at DB level
            DateTime chartRangeStart = new DateTime(start.Year, start.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            DateTime chartRangeEnd = chartRangeStart.AddMonths(monthSpan);
            List<SubscriptionRenewalRequest> chartRequests = await _repository.GetApprovedRenewalRequestsAsync(chartRangeStart, chartRangeEnd);

            for (int i = 0; i < monthSpan; i++)
            {
                DateTime mStart = chartRangeStart.AddMonths(i);
                DateTime mEnd = mStart.AddMonths(1);
                revenueLabels.Add(mStart.ToString("MMM yyyy", new System.Globalization.CultureInfo("tr-TR")));
                decimal monthRevenue = chartRequests
                    .Where(r => r.ApprovedDate!.Value >= mStart && r.ApprovedDate.Value < mEnd)
                    .Sum(r => CalculateAmount(r));
                revenueValues.Add(monthRevenue);
            }

            // ?? Subscription Stats � DB-level counts ????????????
            int activeSubscribers = await _repository.CountActiveSubscriptionsAsync(now);

            int monthlySubscribers = await _repository.CountMonthlySubscribersAsync(now);

            int yearlySubscribers = await _repository.CountYearlySubscribersAsync(now);

            int trialUsers = await _repository.CountTrialUsersAsync(now);

            int expiredUsers = await _repository.CountExpiredUsersAsync(now);

            // ?? Monthly Averages ????????????????????????????????
            int totalMonths = Math.Max(monthSpan, 1);
            int newSubsInPeriod = await _repository.CountApprovedRenewalsInRangeAsync(start, end);
            decimal avgNewSubs = Math.Round((decimal)newSubsInPeriod / totalMonths, 1);
            decimal avgRevenue = Math.Round(totalRevenue / totalMonths, 0);

            // ?? Per-User Revenue Table ??????????????????????????
            List<TenantRevenueDto> tenantRevenues = periodRequests
                .OrderByDescending(r => CalculateAmount(r))
                .Select(r => new TenantRevenueDto
                {
                    CompanyName = r.Tenant?.CompanyName ?? "-",
                    Email = r.Tenant?.Email ?? "-",
                    Plan = r.SelectedPlan + (r.BillingPeriod == BillingPeriod.Annual ? " (Y�ll�k)" : " (Ayl�k)"),
                    AmountPaid = CalculateAmount(r),
                    PaymentDate = r.ApprovedDate
                })
                .ToList();

            // ?? Plan Distribution ???????????????????????????????
            int planMonthly = monthlySubscribers;
            int planYearly = yearlySubscribers;
            int planTrial = trialUsers;

            // ?? Churn � load expired tenants and check renewals ?
            List<ExpiredSubscriptionTenantResult> expiredSubscriptionTenants = await _repository.GetExpiredSubscriptionTenantsAsync(now);

            List<ChurnedTenantDto> churnedTenants = new List<ChurnedTenantDto>();
            foreach (ExpiredSubscriptionTenantResult t in expiredSubscriptionTenants)
            {
                bool hasRenewal = await _repository.HasApprovedRenewalAfterDateAsync(t.Id, t.SubscriptionEndDate);
                if (!hasRenewal)
                {
                    churnedTenants.Add(new ChurnedTenantDto
                    {
                        CompanyName = t.CompanyName,
                        Email = t.Email,
                        ExpiryDate = t.SubscriptionEndDate
                    });
                }
            }

            // Also include trial users who expired and never subscribed
            List<ExpiredTrialTenantResult> expiredTrialTenants = await _repository.GetExpiredTrialTenantsAsync(now);

            foreach (ExpiredTrialTenantResult t in expiredTrialTenants)
            {
                bool hasRenewal = await _repository.HasAnyApprovedRenewalAsync(t.Id);
                if (!hasRenewal)
                {
                    churnedTenants.Add(new ChurnedTenantDto
                    {
                        CompanyName = t.CompanyName,
                        Email = t.Email,
                        ExpiryDate = t.TrialEndDate
                    });
                }
            }

            churnedTenants = churnedTenants.OrderByDescending(c => c.ExpiryDate).ToList();

            // ?? Promo Code Analytics ????????????????????????????
            List<PromoCodeAnalyticsResult> promoResults = await _repository.GetPromoCodeAnalyticsAsync();
            List<PromoCodeAnalyticsDto> promoAnalytics = promoResults.Select(p => new PromoCodeAnalyticsDto
            {
                Code = p.Code,
                UsageCount = p.UsageCount,
                TotalDiscountAmount = p.TotalDiscountAmount
            }).ToList();

            return new AdminReportsDto
            {
                StartDate = start,
                EndDate = end,
                TotalRevenue = totalRevenue,
                RevenueChartLabels = revenueLabels,
                RevenueChartValues = revenueValues,
                ActiveSubscribers = activeSubscribers,
                MonthlySubscribers = monthlySubscribers,
                YearlySubscribers = yearlySubscribers,
                TrialUsers = trialUsers,
                ExpiredUsers = expiredUsers,
                AvgNewSubscribersPerMonth = avgNewSubs,
                AvgRevenuePerMonth = avgRevenue,
                TenantRevenues = tenantRevenues,
                PlanMonthlyCount = planMonthly,
                PlanYearlyCount = planYearly,
                PlanTrialCount = planTrial,
                ChurnCount = churnedTenants.Count,
                ChurnedTenants = churnedTenants,
                PromoCodeAnalytics = promoAnalytics
            };
        }

        private static string GetTenantStatus(Tenant tenant, DateTime now)
        {
            if (tenant.Status == DataStatus.Passive) return "Ask�ya Al�nd�";

            if (tenant.Plan != SubscriptionPlan.Trial)
            {
                return tenant.SubscriptionEndDate.HasValue && tenant.SubscriptionEndDate.Value > now
                    ? $"Aktif Abonelik ({tenant.Plan})"
                    : "Abonelik Sona Erdi";
            }

            return tenant.TrialEndDate > now ? "Deneme" : "Deneme Sona Erdi";
        }

        public async Task<PassiveRecordsDashboardDto> GetPassiveRecordsAsync()
        {
            List<PassiveRecordDto> records = new List<PassiveRecordDto>();

            List<PassiveRecordResult> passiveCustomers = await _repository.GetPassiveCustomersAsync();
            records.AddRange(passiveCustomers.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "M��teri", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveSuppliers = await _repository.GetPassiveSuppliersAsync();
            records.AddRange(passiveSuppliers.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Tedarik�i", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveParts = await _repository.GetPassivePartsAsync();
            records.AddRange(passiveParts.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Yedek Par�a", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveAccessories = await _repository.GetPassiveAccessoriesAsync();
            records.AddRange(passiveAccessories.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Aksesuar", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveUsers = await _repository.GetPassiveUsersAsync();
            records.AddRange(passiveUsers.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Personel", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveRepairs = await _repository.GetPassiveRepairsAsync();
            records.AddRange(passiveRepairs.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Tamir", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passiveDevices = await _repository.GetPassiveDevicesAsync();
            records.AddRange(passiveDevices.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Cihaz", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            List<PassiveRecordResult> passivePurchases = await _repository.GetPassivePurchasesAsync();
            records.AddRange(passivePurchases.Select(r => new PassiveRecordDto
            {
                Id = r.Id, EntityType = "Al\u0131m", DisplayName = r.DisplayName,
                TenantName = r.TenantName, PassiveDate = r.PassiveDate
            }));

            return new PassiveRecordsDashboardDto
            {
                Records = records.OrderByDescending(r => r.PassiveDate).ToList()
            };
        }

        public async Task HardDeletePassiveRecordAsync(string entityType, int id)
        {
            switch (entityType)
            {
                case "M��teri":
                {
                    Customer? entity = await _repository.GetPassiveCustomerAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    bool hasRepairs = await _repository.CustomerHasRepairsAsync(id);
                    if (hasRepairs) throw new InvalidOperationException("Bu m��teriye ait tamir kay�tlar� bulundu�u i�in kal�c� olarak silinemez.");
                    _repository.RemoveCustomer(entity);
                    break;
                }
                case "Tedarik�i":
                {
                    Supplier? entity = await _repository.GetPassiveSupplierAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    bool hasPurchases = await _repository.SupplierHasPurchasesAsync(id);
                    if (hasPurchases) throw new InvalidOperationException("Bu tedarik�iye ait al�m kay�tlar� bulundu�u i�in kal�c� olarak silinemez.");
                    _repository.RemoveSupplier(entity);
                    break;
                }
                case "Yedek Par�a":
                {
                    Part? entity = await _repository.GetPassivePartAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    bool usedInRepair = await _repository.PartUsedInRepairsAsync(id);
                    if (usedInRepair) throw new InvalidOperationException("Bu yedek par�a tamir kay�tlar�nda kullan�ld��� i�in kal�c� olarak silinemez.");
                    _repository.RemovePart(entity);
                    break;
                }
                case "Aksesuar":
                {
                    Accessory? entity = await _repository.GetPassiveAccessoryAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    if (entity.TotalSoldQuantity > 0) throw new InvalidOperationException("Bu aksesuar sat�� ge�mi�i oldu�u i�in kal�c� olarak silinemez.");
                    _repository.RemoveAccessory(entity);
                    break;
                }
                case "Personel":
                {
                    ApplicationUser? entity = await _repository.GetPassiveUserAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    bool hasCreatedUsers = await _repository.UserHasCreatedOtherUsersAsync(id);
                    if (hasCreatedUsers) throw new InvalidOperationException("Bu personel ba�ka kullan�c�lar olu�turdu�u i�in kal�c� olarak silinemez.");
                    _repository.RemoveUser(entity);
                    break;
                }
                case "Tamir":
                {
                    Repair? entity = await _repository.GetPassiveRepairAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    bool hasItems = await _repository.RepairHasItemsAsync(id);
                    if (hasItems) throw new InvalidOperationException("Bu tamir kayd�na ait par�a kay�tlar� bulundu�u i�in kal�c� olarak silinemez.");
                    _repository.RemoveRepair(entity);
                    break;
                }
                case "Cihaz":
                {
                    Device? entity = await _repository.GetPassiveDeviceAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay�t bulunamad�.");
                    _repository.RemoveDevice(entity);
                    break;
                }
                case "Al\u0131m":
                {
                    Purchase? entity = await _repository.GetPassivePurchaseAsync(id);
                    if (entity == null) throw new KeyNotFoundException("Kay\u0131t bulunamad\u0131.");
                    _repository.RemovePurchase(entity);
                    break;
                }
                default:
                    throw new InvalidOperationException("Ge�ersiz kay�t t�r�.");
            }

            await _repository.SaveChangesAsync();
        }

        public async Task<List<SubscriptionPlanDefinition>> GetPlanSettingsAsync()
        {
            return await _repository.GetAllPlanDefinitionsAsync();
        }

        public async Task UpdatePlanSettingsAsync(SubscriptionPlan planType, decimal monthlyPrice, decimal yearlyPrice, int trialDays)
        {
            var plan = await _repository.GetPlanDefinitionByTypeAsync(planType);
            if (plan == null) return;

            plan.MonthlyPrice = monthlyPrice;
            plan.YearlyPrice = yearlyPrice;
            plan.TrialDays = trialDays;
            plan.UpdatedDate = DateTime.UtcNow;
            plan.Status = DataStatus.Updated;

            _repository.UpdatePlanDefinition(plan);
            await _repository.SaveChangesAsync();
        }
    }
}



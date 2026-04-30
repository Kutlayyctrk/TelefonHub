using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Exceptions;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class FeatureAccessService : IFeatureAccessService
    {
        private readonly AppDbContext _context;
        private readonly IDistributedCache _cache;
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

        public FeatureAccessService(AppDbContext context, IDistributedCache cache)
        {
            _context = context;
            _cache = cache;
        }

        private static string TenantLimitsCacheKey(int tenantId) => $"tenant_limits_{tenantId}";
        private static string TenantFeaturesCacheKey(int tenantId) => $"tenant_features_{tenantId}";

        private void InvalidateTenantCache(int tenantId)
        {
            _cache.Remove(TenantLimitsCacheKey(tenantId));
            _cache.Remove(TenantFeaturesCacheKey(tenantId));
        }

        // ?? Quantity Limits ??????????????????????????????????????

        public async Task<bool> CanAddRepairAsync(int tenantId)
        {
            TenantLimitsDto? tenant = await GetTenantLimitsAsync(tenantId);
            if (tenant == null || tenant.MaxRepairs <= 0) return true;

            // Intentional: bypass tenant query filter to count across specific tenant by explicit TenantId
            int currentCount = await _context.Repairs
                .IgnoreQueryFilters()
                .CountAsync(r => r.TenantId == tenantId && r.Status != DataStatus.Passive);

            return currentCount < tenant.MaxRepairs;
        }

        public async Task<bool> CanAddCustomerAsync(int tenantId)
        {
            TenantLimitsDto? tenant = await GetTenantLimitsAsync(tenantId);
            if (tenant == null || tenant.MaxCustomers <= 0) return true;

            // Intentional: bypass tenant query filter to count across specific tenant by explicit TenantId
            int currentCount = await _context.Customers
                .IgnoreQueryFilters()
                .CountAsync(c => c.TenantId == tenantId && c.Status != DataStatus.Passive);

            return currentCount < tenant.MaxCustomers;
        }

        public async Task<bool> CanAddUserAsync(int tenantId)
        {
            TenantLimitsDto? tenant = await GetTenantLimitsAsync(tenantId);
            if (tenant == null || tenant.MaxUsers <= 0) return true;

            // Intentional: bypass tenant query filter to count across specific tenant by explicit TenantId
            int currentCount = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync(u => u.TenantId == tenantId && u.Status != DataStatus.Passive);

            return currentCount < tenant.MaxUsers;
        }

        public async Task<bool> CanAddDeviceAsync(int tenantId)
        {
            TenantLimitsDto? tenant = await GetTenantLimitsAsync(tenantId);
            if (tenant == null || tenant.MaxDevices <= 0) return true;

            // Intentional: bypass tenant query filter to count across specific tenant by explicit TenantId
            int currentCount = await _context.Devices
                .IgnoreQueryFilters()
                .CountAsync(d => d.TenantId == tenantId && d.Status != DataStatus.Passive);

            return currentCount < tenant.MaxDevices;
        }

        public async Task EnsureCanAddRepairAsync(int tenantId)
        {
            if (!await CanAddRepairAsync(tenantId))
                throw new SubscriptionLimitException("Tamir limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task EnsureCanAddCustomerAsync(int tenantId)
        {
            if (!await CanAddCustomerAsync(tenantId))
                throw new SubscriptionLimitException("M��teri limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task EnsureCanAddUserAsync(int tenantId)
        {
            if (!await CanAddUserAsync(tenantId))
                throw new SubscriptionLimitException("Kullan�c� limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task EnsureCanAddDeviceAsync(int tenantId)
        {
            if (!await CanAddDeviceAsync(tenantId))
                throw new SubscriptionLimitException("Cihaz limiti doldu. Plan�n�z� y�kseltin.");
        }

        // ?? Feature Access ???????????????????????????????????????

        public async Task<bool> HasReportsAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasReports ?? false;
        }

        public async Task<bool> HasDetailedReportsAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasDetailedReports ?? false;
        }

        public async Task<bool> HasExpenseManagementAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasExpenseManagement ?? false;
        }

        public async Task<bool> HasStaffRolesAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasStaffRoles ?? false;
        }

        public async Task<bool> HasStaffGoalsAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasStaffGoals ?? false;
        }

        public async Task<bool> HasPrioritySupportAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.PrioritySupport ?? false;
        }

        public async Task<bool> HasMobileBarcodeSalesAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasMobileBarcodeSales ?? false;
        }

        public async Task<bool> HasSuspiciousTransactionAccessAsync(int tenantId)
        {
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            return tenant?.HasSuspiciousTransaction ?? false;
        }

        // ?? Branch & Sales Personnel Limits ??????????????????????

        public async Task<bool> CanAddBranchAsync(int tenantOwnerId)
        {
            // Intentional: TenantOwner has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            var ownerData = await _context.TenantOwners
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive)
                .Select(o => new
                {
                    CurrentBranchCount = o.Tenants.Count(t => t.Status != DataStatus.Passive),
                    MaxBranches = o.Tenants
                        .Where(t => t.Status != DataStatus.Passive)
                        .Select(t => t.MaxBranches)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            if (ownerData == null) return true;
            if (ownerData.MaxBranches <= 0) return true; // 0 = unlimited
            return ownerData.CurrentBranchCount < ownerData.MaxBranches;
        }

        public async Task EnsureCanAddBranchAsync(int tenantOwnerId)
        {
            if (!await CanAddBranchAsync(tenantOwnerId))
                throw new SubscriptionLimitException("�ube limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task<bool> CanAddSalesPersonnelAsync(int tenantId)
        {
            TenantLimitsDto? tenant = await GetTenantLimitsAsync(tenantId);
            if (tenant == null || tenant.MaxSalesPersonnel <= 0) return true;

            // Intentional: bypass user query filter to count SatisPersoneli across specific tenant
            int currentCount = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync(u => u.TenantId == tenantId
                    && u.Status != DataStatus.Passive
                    && (u.TenantRole & TenantRole.SatisPersoneli) == TenantRole.SatisPersoneli);

            return currentCount < tenant.MaxSalesPersonnel;
        }

        public async Task EnsureCanAddSalesPersonnelAsync(int tenantId)
        {
            if (!await CanAddSalesPersonnelAsync(tenantId))
                throw new SubscriptionLimitException("Sat�� personeli limiti doldu. Plan�n�z� y�kseltin.");
        }

        // ?? Monthly Quota Checks ????????????????????????????????

        public async Task<bool> CanAddRepairMonthlyAsync(int tenantId)
        {
            await ResetMonthlyUsageIfNeededAsync(tenantId);
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            var tenantData = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new { t.MaxRepairs, t.CurrentRepairsThisMonth })
                .FirstOrDefaultAsync();
            if (tenantData == null) return false;
            if (tenantData.MaxRepairs <= 0) return true; // 0 = unlimited
            return tenantData.CurrentRepairsThisMonth < tenantData.MaxRepairs;
        }

        public async Task EnsureCanAddRepairMonthlyAsync(int tenantId)
        {
            if (!await CanAddRepairMonthlyAsync(tenantId))
                throw new SubscriptionLimitException($"Ayl�k tamir limitinize ula�t�n�z. Plan�n�z� y�kseltin.");
        }

        public async Task<bool> CanUseBarcodeAsync(int tenantId)
        {
            await ResetMonthlyUsageIfNeededAsync(tenantId);
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            if (tenant == null) return false;
            if (tenant.MaxBarcodeLabels == null) return false; // Feature not available
            if (tenant.MaxBarcodeLabels == 0) return true;     // Unlimited
            return tenant.CurrentBarcodesThisMonth < tenant.MaxBarcodeLabels;
        }

        public async Task<bool> CanUseSMSAsync(int tenantId)
        {
            await ResetMonthlyUsageIfNeededAsync(tenantId);
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            if (tenant == null) return false;

            // New subscribers: SMS is included in the plan, no separate package needed
            if (tenant.SmsIncludedInPlan)
            {
                if (tenant.MaxSMS == null) return false;
                if (tenant.MaxSMS == 0) return true;
                return tenant.CurrentSMSThisMonth < tenant.MaxSMS;
            }

            // Legacy subscribers: SMS requires an active SMS package
            if (!tenant.HasSmsPackage || !tenant.SmsPackageEndDate.HasValue || tenant.SmsPackageEndDate.Value <= DateTime.UtcNow)
                return false;
            if (tenant.MaxSMS == null) return false;
            if (tenant.MaxSMS == 0) return true;
            return tenant.CurrentSMSThisMonth < tenant.MaxSMS;
        }

        public async Task<bool> CanUsePDFCatalogAsync(int tenantId)
        {
            await ResetMonthlyUsageIfNeededAsync(tenantId);
            TenantFeaturesDto? tenant = await GetTenantFeaturesAsync(tenantId);
            if (tenant == null) return false;
            if (tenant.MaxPDFCatalogs == null) return false;
            if (tenant.MaxPDFCatalogs == 0) return true;
            return tenant.CurrentPDFsThisMonth < tenant.MaxPDFCatalogs;
        }

        public async Task EnsureCanUseBarcodeAsync(int tenantId)
        {
            if (!await CanUseBarcodeAsync(tenantId))
                throw new SubscriptionLimitException("Barkod etiketi limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task EnsureCanUseSMSAsync(int tenantId)
        {
            if (!await CanUseSMSAsync(tenantId))
                throw new SubscriptionLimitException("SMS limiti doldu. Plan�n�z� y�kseltin.");
        }

        public async Task EnsureCanUsePDFCatalogAsync(int tenantId)
        {
            if (!await CanUsePDFCatalogAsync(tenantId))
                throw new SubscriptionLimitException("PDF katalog limiti doldu. Plan�n�z� y�kseltin.");
        }

        // ?? Usage Increment ?????????????????????????????????????

        public async Task IncrementRepairUsageAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant == null) return;

            tenant.CurrentRepairsThisMonth++;
            await _context.SaveChangesAsync();
            InvalidateTenantCache(tenantId);
        }

        public async Task IncrementBarcodeUsageAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant == null) return;

            tenant.CurrentBarcodesThisMonth++;
            await _context.SaveChangesAsync();
            InvalidateTenantCache(tenantId);
        }

        public async Task IncrementSMSUsageAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant == null) return;

            tenant.CurrentSMSThisMonth++;
            await _context.SaveChangesAsync();
            InvalidateTenantCache(tenantId);
        }

        public async Task IncrementPDFUsageAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant == null) return;

            tenant.CurrentPDFsThisMonth++;
            await _context.SaveChangesAsync();
            InvalidateTenantCache(tenantId);
        }

        // ?? Usage Reset ?????????????????????????????????????????

        public async Task ResetMonthlyUsageIfNeededAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant == null) return;

            DateTime now = DateTime.UtcNow;
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            if (tenant.UsageResetDate == null || tenant.UsageResetDate < thisMonthStart)
            {
                tenant.CurrentRepairsThisMonth = 0;
                tenant.CurrentBarcodesThisMonth = 0;
                tenant.CurrentSMSThisMonth = 0;
                tenant.CurrentPDFsThisMonth = 0;
                tenant.UsageResetDate = thisMonthStart;
                await _context.SaveChangesAsync();
                InvalidateTenantCache(tenantId);
            }
        }

        public async Task ResetAllTenantsMonthlyUsageAsync()
        {
            DateTime now = DateTime.UtcNow;
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            List<Tenant> tenantsToReset = await _context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.Status != DataStatus.Passive
                    && (t.UsageResetDate == null || t.UsageResetDate < thisMonthStart))
                .ToListAsync();

            foreach (Tenant tenant in tenantsToReset)
            {
                tenant.CurrentRepairsThisMonth = 0;
                tenant.CurrentBarcodesThisMonth = 0;
                tenant.CurrentSMSThisMonth = 0;
                tenant.CurrentPDFsThisMonth = 0;
                tenant.UsageResetDate = thisMonthStart;
            }

            if (tenantsToReset.Count > 0)
            {
                await _context.SaveChangesAsync();
                foreach (Tenant tenant in tenantsToReset)
                    InvalidateTenantCache(tenant.Id);
            }
        }

        // ?? Plan Feature Summary ????????????????????????????????

        public async Task<TenantFeatureSummaryDto> GetFeatureSummaryAsync(int tenantId)
        {
            await ResetMonthlyUsageIfNeededAsync(tenantId);

            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            TenantFeatureSummaryDto? tenant = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new TenantFeatureSummaryDto
                {
                    PlanName = t.Plan.ToString(),
                    MaxUsers = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxUsers,
                    MaxCustomers = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxCustomers,
                    MaxRepairs = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxRepairs,
                    MaxBranches = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxBranches,
                    MaxSalesPersonnel = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxSalesPersonnel,
                    HasReports = t.HasReports,
                    HasDetailedReports = t.HasDetailedReports,
                    HasExpenseManagement = t.HasExpenseManagement,
                    HasStaffRoles = t.HasStaffRoles,
                    HasStaffGoals = t.HasStaffGoals,
                    PrioritySupport = t.PrioritySupport,
                    HasMobileBarcodeSales = t.HasMobileBarcodeSales,
                    HasSuspiciousTransaction = t.HasSuspiciousTransaction,
                    MaxBarcodeLabels = t.MaxBarcodeLabels,
                    MaxSMS = t.HasSmsPackage && t.SmsPackageEndDate.HasValue && t.SmsPackageEndDate.Value > DateTime.UtcNow
                        ? t.MaxSMS
                        : null,
                    MaxPDFCatalogs = t.MaxPDFCatalogs,
                    CurrentRepairsThisMonth = t.CurrentRepairsThisMonth,
                    CurrentBarcodesThisMonth = t.CurrentBarcodesThisMonth,
                    CurrentSMSThisMonth = t.CurrentSMSThisMonth,
                    CurrentPDFsThisMonth = t.CurrentPDFsThisMonth
                })
                .FirstOrDefaultAsync();

            if (tenant == null)
                return new TenantFeatureSummaryDto();

            // Intentional: bypass user query filter to count users for a specific tenant by explicit TenantId
            tenant.CurrentUsers = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync(u => u.TenantId == tenantId && u.Status != DataStatus.Passive);

            // Count users with SatisPersoneli role
            tenant.CurrentSalesPersonnel = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync(u => u.TenantId == tenantId
                    && u.Status != DataStatus.Passive
                    && (u.TenantRole & TenantRole.SatisPersoneli) == TenantRole.SatisPersoneli);

            return tenant;
        }

        // ?? Private Helpers ?????????????????????????????????????

        private async Task<TenantLimitsDto?> GetTenantLimitsAsync(int tenantId)
        {
            string cacheKey = TenantLimitsCacheKey(tenantId);
            string? cachedJson = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedJson))
                return JsonSerializer.Deserialize<TenantLimitsDto>(cachedJson);

            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            TenantLimitsDto? result = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new TenantLimitsDto
                {
                    Plan = t.Plan,
                    MaxRepairs = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxRepairs,
                    MaxCustomers = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxCustomers,
                    MaxUsers = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxUsers,
                    MaxDevices = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxDevices,
                    MaxBranches = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxBranches,
                    MaxSalesPersonnel = t.Plan == SubscriptionPlan.Zincir ? 0 : t.MaxSalesPersonnel
                })
                .FirstOrDefaultAsync();

            if (result != null)
            {
                string json = JsonSerializer.Serialize(result);
                await _cache.SetStringAsync(cacheKey, json, new DistributedCacheEntryOptions
                {
                    SlidingExpiration = CacheDuration
                });
            }

            return result;
        }

        private async Task<TenantFeaturesDto?> GetTenantFeaturesAsync(int tenantId)
        {
            string cacheKey = TenantFeaturesCacheKey(tenantId);
            string? cachedJson = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedJson))
                return JsonSerializer.Deserialize<TenantFeaturesDto>(cachedJson);

            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            TenantFeaturesDto? result = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new TenantFeaturesDto
                {
                    HasReports = t.HasReports,
                    HasDetailedReports = t.HasDetailedReports,
                    HasExpenseManagement = t.HasExpenseManagement,
                    HasStaffRoles = t.HasStaffRoles,
                    HasStaffGoals = t.HasStaffGoals,
                    PrioritySupport = t.PrioritySupport,
                    HasMobileBarcodeSales = t.HasMobileBarcodeSales,
                    HasSuspiciousTransaction = t.HasSuspiciousTransaction,
                    MaxBarcodeLabels = t.MaxBarcodeLabels,
                    MaxSMS = t.MaxSMS,
                    MaxPDFCatalogs = t.MaxPDFCatalogs,
                    CurrentBarcodesThisMonth = t.CurrentBarcodesThisMonth,
                    CurrentSMSThisMonth = t.CurrentSMSThisMonth,
                    CurrentPDFsThisMonth = t.CurrentPDFsThisMonth,
                    HasSmsPackage = t.HasSmsPackage,
                    SmsPackageEndDate = t.SmsPackageEndDate,
                    SmsIncludedInPlan = t.SmsIncludedInPlan
                })
                .FirstOrDefaultAsync();

            if (result != null)
            {
                string json = JsonSerializer.Serialize(result);
                await _cache.SetStringAsync(cacheKey, json, new DistributedCacheEntryOptions
                {
                    SlidingExpiration = CacheDuration
                });
            }

            return result;
        }

        private class TenantLimitsDto
        {
            public SubscriptionPlan Plan { get; set; }
            public int MaxRepairs { get; set; }
            public int MaxCustomers { get; set; }
            public int MaxUsers { get; set; }
            public int MaxDevices { get; set; }
            public int MaxBranches { get; set; }
            public int MaxSalesPersonnel { get; set; }
        }

        private class TenantFeaturesDto
        {
            public bool HasReports { get; set; }
            public bool HasDetailedReports { get; set; }
            public bool HasExpenseManagement { get; set; }
            public bool HasStaffRoles { get; set; }
            public bool HasStaffGoals { get; set; }
            public bool PrioritySupport { get; set; }
            public bool HasMobileBarcodeSales { get; set; }
            public bool HasSuspiciousTransaction { get; set; }
            public int? MaxBarcodeLabels { get; set; }
            public int? MaxSMS { get; set; }
            public int? MaxPDFCatalogs { get; set; }
            public int CurrentBarcodesThisMonth { get; set; }
            public int CurrentSMSThisMonth { get; set; }
            public int CurrentPDFsThisMonth { get; set; }
            public bool HasSmsPackage { get; set; }
            public DateTime? SmsPackageEndDate { get; set; }
            public bool SmsIncludedInPlan { get; set; }
        }
    }
}

using TT.Application.DTOs.Tenant;

using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ISuperAdminService
    {
        Task SeedSuperAdminAsync();
        Task<SuperAdminDashboardDto> GetDashboardAsync();
        Task<TenantGrowthChartDto> GetTenantGrowthDataAsync(string period);
        Task<IEnumerable<TenantReadDto>> GetAllTenantsAsync();
        Task<SuperAdminTenantDetailsDto?> GetTenantDetailsAsync(int tenantId);
        Task<AdminReportsDto> GetReportsAsync(DateTime? startDate, DateTime? endDate);
        Task UpdateSubscriptionEndDateAsync(int tenantId, DateTime endDate);
        Task UpdateTrialEndDateAsync(int tenantId, DateTime endDate);
        Task AssignManualSubscriptionAsync(int tenantId, SubscriptionPlan plan, BillingPeriod billingPeriod, DateTime endDate);
        Task AssignSmsPackageAsync(int tenantId, DateTime endDate);
        Task SuspendTenantAsync(int tenantId);
        Task ActivateTenantAsync(int tenantId);
        Task DeleteTenantAsync(int tenantId);
        Task<PassiveRecordsDashboardDto> GetPassiveRecordsAsync();
        Task HardDeletePassiveRecordAsync(string entityType, int id);
        
        // Plan settings
        Task<List<SubscriptionPlanDefinition>> GetPlanSettingsAsync();
        Task UpdatePlanSettingsAsync(SubscriptionPlan planType, decimal monthlyPrice, decimal yearlyPrice, int trialDays);
    }
}

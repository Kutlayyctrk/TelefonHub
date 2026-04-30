  
namespace TT.Application.Services
{
    public interface IFeatureAccessService
    {
        // Quantity Limits
        Task<bool> CanAddRepairAsync(int tenantId);
        Task<bool> CanAddCustomerAsync(int tenantId);
        Task<bool> CanAddUserAsync(int tenantId);
        Task<bool> CanAddDeviceAsync(int tenantId);
        Task EnsureCanAddRepairAsync(int tenantId);
        Task EnsureCanAddCustomerAsync(int tenantId);
        Task EnsureCanAddUserAsync(int tenantId);
        Task EnsureCanAddDeviceAsync(int tenantId);

        // Branch & Sales Personnel Limits
        Task<bool> CanAddBranchAsync(int tenantOwnerId);
        Task EnsureCanAddBranchAsync(int tenantOwnerId);
        Task<bool> CanAddSalesPersonnelAsync(int tenantId);
        Task EnsureCanAddSalesPersonnelAsync(int tenantId);

        // Feature Access
        Task<bool> HasReportsAccessAsync(int tenantId);
        Task<bool> HasDetailedReportsAccessAsync(int tenantId);
        Task<bool> HasExpenseManagementAccessAsync(int tenantId);
        Task<bool> HasStaffRolesAccessAsync(int tenantId);
        Task<bool> HasStaffGoalsAccessAsync(int tenantId);
        Task<bool> HasPrioritySupportAsync(int tenantId);
        Task<bool> HasMobileBarcodeSalesAccessAsync(int tenantId);
        Task<bool> HasSuspiciousTransactionAccessAsync(int tenantId);

        // Monthly Quota Checks
        Task<bool> CanAddRepairMonthlyAsync(int tenantId);
        Task EnsureCanAddRepairMonthlyAsync(int tenantId);
        Task<bool> CanUseBarcodeAsync(int tenantId);
        Task<bool> CanUseSMSAsync(int tenantId);
        Task<bool> CanUsePDFCatalogAsync(int tenantId);
        Task EnsureCanUseBarcodeAsync(int tenantId);
        Task EnsureCanUseSMSAsync(int tenantId);
        Task EnsureCanUsePDFCatalogAsync(int tenantId);

        // Usage Increment
        Task IncrementRepairUsageAsync(int tenantId);
        Task IncrementBarcodeUsageAsync(int tenantId);
        Task IncrementSMSUsageAsync(int tenantId);
        Task IncrementPDFUsageAsync(int tenantId);

        // Usage Reset
        Task ResetMonthlyUsageIfNeededAsync(int tenantId);
        Task ResetAllTenantsMonthlyUsageAsync();

        // Plan Feature Summary
        Task<TenantFeatureSummaryDto> GetFeatureSummaryAsync(int tenantId);
    }
}

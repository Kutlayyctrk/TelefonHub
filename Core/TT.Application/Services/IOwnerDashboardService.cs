using System.Collections.Generic;
using System.Threading.Tasks;

namespace TT.Application.Services
{
    public interface IOwnerDashboardService
    {
        Task<OwnerDashboardDto?> GetOwnerDashboardAsync(int tenantOwnerId);
        Task<bool> ValidateOwnerTenantAsync(int tenantOwnerId, int tenantId);
        Task<OwnerRevenueExpenseReportDto?> GetRevenueExpenseReportAsync(int tenantOwnerId, DateTime startDate, DateTime endDate);
        Task<OwnerBranchComparisonReportDto?> GetBranchComparisonReportAsync(int tenantOwnerId, int year, int month, List<int>? selectedTenantIds = null);
        Task<OwnerTargetDistributionDto?> GetTargetDistributionAsync(int tenantOwnerId, int year, int month);
        Task<bool> SaveBranchTargetAsync(int tenantOwnerId, int userId, OwnerSaveBranchTargetRequest request);
        Task<List<OwnerBranchSettingsDto>> GetBranchSettingsAsync(int tenantOwnerId);
        Task<bool> ToggleManagerCanViewProfitAsync(int tenantOwnerId, int tenantId, bool canViewProfit);
    }
}

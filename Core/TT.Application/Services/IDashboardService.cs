using System.Threading.Tasks;
using TT.Application.DTOs.Dashboard;

namespace TT.Application.Services
{
    public interface IDashboardService
    {
        Task<DashboardSummaryDto> GetSummaryAsync(int tenantId);
    }
}

using TT.Application.DTOs.SubscriptionRenewal;

namespace TT.Application.Services
{
    public interface ISubscriptionRenewalService
    {
        // Tenant User
        Task<int> CreateRequestAsync(int tenantId, RenewalRequestCreateDto dto, string? receiptFilePath);
        Task<bool> HasPendingRequestAsync(int tenantId);
        Task<List<RenewalRequestReadDto>> GetRequestsByTenantAsync(int tenantId);

        // Super Admin
        Task<RenewalRequestsDashboardDto> GetDashboardAsync();
        Task<RenewalRequestReadDto?> GetRequestDetailsAsync(int requestId);
        Task ApproveRequestAsync(int requestId, int approvedByUserId);
        Task RejectRequestAsync(int requestId, string reason, int rejectedByUserId);
    }
}

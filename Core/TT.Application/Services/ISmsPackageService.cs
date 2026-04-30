using TT.Application.DTOs.SmsPackage;

namespace TT.Application.Services
{
    public interface ISmsPackageService
    {
        // Tenant User
        Task<int> CreateRequestAsync(int tenantId, SmsPackageRequestCreateDto dto, string? receiptFilePath);
        Task<bool> HasPendingRequestAsync(int tenantId);
        Task<List<SmsPackageRequestReadDto>> GetRequestsByTenantAsync(int tenantId);
        Task<bool> HasActiveSmsPackageAsync(int tenantId);

        // Super Admin
        Task<SmsPackageRequestsDashboardDto> GetDashboardAsync();
        Task<SmsPackageRequestReadDto?> GetRequestDetailsAsync(int requestId);
        Task ApproveRequestAsync(int requestId, int approvedByUserId);
        Task RejectRequestAsync(int requestId, string reason, int rejectedByUserId);
        Task RevokeSmsPackageAsync(int tenantId, int revokedByUserId);
    }
}

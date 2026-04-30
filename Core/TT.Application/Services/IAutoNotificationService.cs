using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface IAutoNotificationService
    {
        // Role-based: send to all users of a specific role within a tenant
        Task SendToRoleAsync(int tenantId, TenantRole role, string title, string message, NotificationType type, string? url = null);

        // User-specific: send to a single user
        Task SendToUserAsync(int tenantId, int userId, string title, string message, NotificationType type, string? url = null);
    }
}

using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface IPushNotificationService
    {
        Task SubscribeAsync(int userId, int? tenantId, string endpoint, string p256dh, string auth);
        Task UnsubscribeAsync(string endpoint);
        Task SendPushToUserAsync(int userId, string title, string message);
        Task SendPushToTenantAsync(int tenantId, string title, string message);
        Task SendPushToTenantRoleAsync(int tenantId, TenantRole role, string title, string message);
        Task SendPushToAllAsync(string title, string message);
    }
}

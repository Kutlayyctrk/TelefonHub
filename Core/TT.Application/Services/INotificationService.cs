using TT.Application.DTOs.Notification;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface INotificationService
    {
        // Super Admin
        Task CreateNotificationAsync(NotificationCreateDto dto, int createdByUserId);
        Task<List<NotificationReadDto>> GetAllNotificationsAsync();
        Task DeleteNotificationAsync(int notificationId);

        // Tenant User
        Task<NotificationBellDto> GetBellDataAsync(int userId, int? tenantId, TenantRole? userRole = null);
        Task<List<NotificationReadDto>> GetNotificationsForUserAsync(int userId, int? tenantId, TenantRole? userRole = null, string? filter = null);
        Task MarkAsReadAsync(int notificationId, int userId);
        Task MarkAllAsReadAsync(int userId, int? tenantId);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Notification;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class AutoNotificationService : IAutoNotificationService
    {
        private readonly AppDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly ILogger<AutoNotificationService> _logger;

        public AutoNotificationService(
            AppDbContext context,
            INotificationService notificationService,
            ILogger<AutoNotificationService> logger)
        {
            _context = context;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task SendToRoleAsync(int tenantId, TenantRole role, string title, string message, NotificationType type, string? url = null)
        {
            try
            {
                // Find a system user within the tenant to use as createdByUserId
                int systemUserId = await GetSystemUserIdAsync(tenantId);

                NotificationCreateDto dto = new NotificationCreateDto
                {
                    Title = title,
                    Message = message,
                    Type = type,
                    TargetType = NotificationTargetType.SpecificRole,
                    TargetTenantId = tenantId,
                    TargetRole = role,
                    Url = url
                };

                await _notificationService.CreateNotificationAsync(dto, systemUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoNotification SendToRoleAsync failed. TenantId={TenantId}, Role={Role}, Title={Title}", tenantId, role, title);
            }
        }

        public async Task SendToUserAsync(int tenantId, int userId, string title, string message, NotificationType type, string? url = null)
        {
            try
            {
                NotificationCreateDto dto = new NotificationCreateDto
                {
                    Title = title,
                    Message = message,
                    Type = type,
                    TargetType = NotificationTargetType.SpecificTenant,
                    TargetTenantId = tenantId,
                    Url = url
                };

                await _notificationService.CreateNotificationAsync(dto, userId);

                // Also send push directly to the specific user
                // (SpecificTenant push goes to all users, so send targeted push separately is not needed
                //  — the notification is visible to all in the tenant but filtered by role in GetVisibleNotificationsQuery)
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AutoNotification SendToUserAsync failed. TenantId={TenantId}, UserId={UserId}, Title={Title}", tenantId, userId, title);
            }
        }

        private async Task<int> GetSystemUserIdAsync(int tenantId)
        {
            // Find the first Yönetici user in the tenant as the "system" sender
            int userId = await _context.Users
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive && (u.TenantRole & TenantRole.Yonetici) != 0)
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            if (userId == 0)
            {
                // Fallback: any active user in the tenant
                userId = await _context.Users
                    .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                    .Select(u => u.Id)
                    .FirstOrDefaultAsync();
            }

            return userId > 0 ? userId : 1;
        }
    }
}

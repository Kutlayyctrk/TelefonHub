using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Notification;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

using TT.Domain.Utilities;
namespace TT.Persistence.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _context;
        private readonly IPushNotificationService _pushService;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(AppDbContext context, IPushNotificationService pushService, ILogger<NotificationService> logger)
        {
            _context = context;
            _pushService = pushService;
            _logger = logger;
        }

        public async Task CreateNotificationAsync(NotificationCreateDto dto, int createdByUserId)
        {
            // Deduplication: skip if the same notification (title + target tenant) was created in the last 5 minutes
            DateTime deduplicationWindow = TTDateTime.Now.AddMinutes(-5);
            bool isDuplicate = await _context.Notifications
                .IgnoreQueryFilters()
                .AnyAsync(n =>
                    n.Title == dto.Title
                    && n.TargetTenantId == dto.TargetTenantId
                    && n.TargetType == dto.TargetType
                    && n.CreatedDate >= deduplicationWindow
                    && n.Status != DataStatus.Passive);

            if (isDuplicate)
            {
                _logger.LogInformation("Duplicate notification skipped: {Title} for TenantId={TenantId}", dto.Title, dto.TargetTenantId);
                return;
            }

            Notification notification = new Notification
            {
                Title = dto.Title,
                Message = dto.Message,
                Type = dto.Type,
                TargetType = dto.TargetType,
                TargetTenantId = dto.TargetType == NotificationTargetType.SpecificTenant || dto.TargetType == NotificationTargetType.SpecificRole
                    ? dto.TargetTenantId : null,
                TargetRole = dto.TargetType == NotificationTargetType.SpecificRole ? dto.TargetRole : null,
                Url = dto.Url,
                CreatedByUserId = createdByUserId,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // Send push notification (await so DbContext is still alive)
            try
            {
                if (dto.TargetType == NotificationTargetType.SpecificRole && dto.TargetTenantId.HasValue && dto.TargetRole.HasValue)
                {
                    await _pushService.SendPushToTenantRoleAsync(dto.TargetTenantId.Value, dto.TargetRole.Value, dto.Title, dto.Message);
                }
                else if (dto.TargetType == NotificationTargetType.SpecificTenant && dto.TargetTenantId.HasValue)
                {
                    await _pushService.SendPushToTenantAsync(dto.TargetTenantId.Value, dto.Title, dto.Message);
                }
                else
                {
                    await _pushService.SendPushToAllAsync(dto.Title, dto.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending push notifications for notification {Title}", dto.Title);
            }
        }

        public async Task<List<NotificationReadDto>> GetAllNotificationsAsync()
        {
            // Intentional: SuperAdmin-only operation — Notification has no tenant filter; must see all notifications
            return await _context.Notifications
                .IgnoreQueryFilters()
                .Where(n => n.Status != DataStatus.Passive)
                .OrderByDescending(n => n.CreatedDate)
                .Select(n => new NotificationReadDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    TargetType = n.TargetType,
                    TargetTenantId = n.TargetTenantId,
                    TargetTenantName = n.TargetTenant != null ? n.TargetTenant.CompanyName : null,
                    TargetRole = n.TargetRole,
                    Url = n.Url,
                    CreatedDate = n.CreatedDate,
                    ReadCount = n.NotificationReads.Count
                })
                .ToListAsync();
        }

        public async Task DeleteNotificationAsync(int notificationId)
        {
            // Intentional: SuperAdmin-only operation — must access any notification by ID
            Notification? notification = await _context.Notifications
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(n => n.Id == notificationId);

            if (notification == null) return;

            notification.Status = DataStatus.Passive;
            notification.PassiveDate = TTDateTime.Now;
            await _context.SaveChangesAsync();
        }

        public async Task<NotificationBellDto> GetBellDataAsync(int userId, int? tenantId, TenantRole? userRole = null)
        {
            List<NotificationReadDto> notifications = await GetVisibleNotificationsQuery(tenantId, userRole)
                .OrderByDescending(n => n.CreatedDate)
                .Take(5)
                .Select(n => new NotificationReadDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    Url = n.Url,
                    CreatedDate = n.CreatedDate,
                    IsRead = n.NotificationReads.Any(r => r.UserId == userId)
                })
                .ToListAsync();

            int unreadCount = await GetVisibleNotificationsQuery(tenantId, userRole)
                .Where(n => !n.NotificationReads.Any(r => r.UserId == userId))
                .CountAsync();

            return new NotificationBellDto
            {
                UnreadCount = unreadCount,
                RecentNotifications = notifications
            };
        }

        public async Task<List<NotificationReadDto>> GetNotificationsForUserAsync(int userId, int? tenantId, TenantRole? userRole = null, string? filter = null)
        {
            IQueryable<Notification> query = GetVisibleNotificationsQuery(tenantId, userRole);

            if (filter == "unread")
                query = query.Where(n => !n.NotificationReads.Any(r => r.UserId == userId));
            else if (filter == "read")
                query = query.Where(n => n.NotificationReads.Any(r => r.UserId == userId));

            return await query
                .OrderByDescending(n => n.CreatedDate)
                .Select(n => new NotificationReadDto
                {
                    Id = n.Id,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    Url = n.Url,
                    CreatedDate = n.CreatedDate,
                    IsRead = n.NotificationReads.Any(r => r.UserId == userId)
                })
                .ToListAsync();
        }

        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            bool exists = await _context.NotificationReads
                .AnyAsync(r => r.NotificationId == notificationId && r.UserId == userId);

            if (!exists)
            {
                _context.NotificationReads.Add(new NotificationRead
                {
                    NotificationId = notificationId,
                    UserId = userId,
                    ReadDate = TTDateTime.Now
                });
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsReadAsync(int userId, int? tenantId)
        {
            List<int> unreadIds = await GetVisibleNotificationsQuery(tenantId)
                .Where(n => !n.NotificationReads.Any(r => r.UserId == userId))
                .Select(n => n.Id)
                .ToListAsync();

            foreach (int id in unreadIds)
            {
                _context.NotificationReads.Add(new NotificationRead
                {
                    NotificationId = id,
                    UserId = userId,
                    ReadDate = TTDateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }

        private IQueryable<Notification> GetVisibleNotificationsQuery(int? tenantId, TenantRole? userRole = null)
        {
            DateTime now = TTDateTime.Now;
            DateTime oneWeekAgo = now.AddDays(-7);

            // Intentional: Notification entity has no tenant query filter; must query across all notifications
            // and manually filter by target type and tenant ID
            return _context.Notifications
                .IgnoreQueryFilters()
                .Where(n => n.Status != DataStatus.Passive)
                .Where(n => n.CreatedDate >= oneWeekAgo)
                .Where(n =>
                    n.TargetType == NotificationTargetType.AllTenants
                    || (n.TargetType == NotificationTargetType.SpecificTenant && n.TargetTenantId == tenantId)
                    || (n.TargetType == NotificationTargetType.SpecificRole && n.TargetTenantId == tenantId
                        && n.TargetRole.HasValue && userRole.HasValue && (n.TargetRole.Value & userRole.Value) != 0)
                    || (n.TargetType == NotificationTargetType.TrialTenants
                        // Intentional: Tenant entity has no tenant query filter
                        && _context.Tenants.IgnoreQueryFilters().Any(t => t.Id == tenantId && t.Plan == SubscriptionPlan.Trial && t.TrialEndDate > now))
                    || (n.TargetType == NotificationTargetType.ActiveTenants
                        // Intentional: Tenant entity has no tenant query filter
                        && _context.Tenants.IgnoreQueryFilters().Any(t => t.Id == tenantId && t.Plan != SubscriptionPlan.Trial && t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value > now))
                    || (n.TargetType == NotificationTargetType.ExpiredTenants
                        // Intentional: Tenant entity has no tenant query filter
                        && _context.Tenants.IgnoreQueryFilters().Any(t => t.Id == tenantId
                            && ((t.Plan == SubscriptionPlan.Trial && t.TrialEndDate <= now)
                                || (t.Plan != SubscriptionPlan.Trial && t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value <= now))))
                );
        }
    }
}

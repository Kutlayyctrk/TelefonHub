using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;
using WebPush;
using PushSub = TT.Domain.Entities.PushSubscription;

namespace TT.Persistence.Services
{
    public class PushNotificationService : IPushNotificationService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PushNotificationService> _logger;

        public PushNotificationService(AppDbContext context, IConfiguration configuration, ILogger<PushNotificationService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SubscribeAsync(int userId, int? tenantId, string endpoint, string p256dh, string auth)
        {
            // Check if this endpoint already exists
            var existing = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Endpoint == endpoint);

            if (existing != null)
            {
                // Update existing subscription
                existing.UserId = userId;
                existing.TenantId = tenantId;
                existing.P256dh = p256dh;
                existing.Auth = auth;
                existing.UpdatedDate = TTDateTime.Now;
                existing.Status = DataStatus.Inserted;
            }
            else
            {
                _context.PushSubscriptions.Add(new PushSub
                {
                    UserId = userId,
                    TenantId = tenantId,
                    Endpoint = endpoint,
                    P256dh = p256dh,
                    Auth = auth,
                    CreatedDate = TTDateTime.Now,
                    Status = DataStatus.Inserted
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task UnsubscribeAsync(string endpoint)
        {
            var subscription = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Endpoint == endpoint);

            if (subscription != null)
            {
                subscription.Status = DataStatus.Passive;
                subscription.PassiveDate = TTDateTime.Now;
                await _context.SaveChangesAsync();
            }
        }

        public async Task SendPushToUserAsync(int userId, string title, string message)
        {
            var subscriptions = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => s.UserId == userId && s.Status != DataStatus.Passive)
                .ToListAsync();

            await SendPushToSubscriptionsAsync(subscriptions, title, message);
        }

        public async Task SendPushToTenantAsync(int tenantId, string title, string message)
        {
            var subscriptions = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => s.TenantId == tenantId && s.Status != DataStatus.Passive)
                .ToListAsync();

            await SendPushToSubscriptionsAsync(subscriptions, title, message);
        }

        public async Task SendPushToAllAsync(string title, string message)
        {
            var subscriptions = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => s.Status != DataStatus.Passive)
                .ToListAsync();

            await SendPushToSubscriptionsAsync(subscriptions, title, message);
        }

        public async Task SendPushToTenantRoleAsync(int tenantId, TenantRole role, string title, string message)
        {
            var userIds = await _context.Users
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive && (u.TenantRole & role) != 0)
                .Select(u => u.Id)
                .ToListAsync();

            if (userIds.Count == 0) return;

            var subscriptions = await _context.PushSubscriptions
                .IgnoreQueryFilters()
                .Where(s => userIds.Contains(s.UserId) && s.Status != DataStatus.Passive)
                .ToListAsync();

            await SendPushToSubscriptionsAsync(subscriptions, title, message);
        }

        private async Task SendPushToSubscriptionsAsync(List<PushSub> subscriptions, string title, string message)
        {
            _logger.LogInformation("[Push] Attempting to send push to {Count} subscription(s). Title: {Title}", subscriptions.Count, title);

            if (subscriptions.Count == 0)
            {
                _logger.LogWarning("[Push] No active subscriptions found. No push sent.");
                return;
            }

            var vapidSettings = _configuration.GetSection("VapidSettings");
            var subject = vapidSettings["Subject"];
            var publicKey = vapidSettings["PublicKey"];
            var privateKey = vapidSettings["PrivateKey"];

            if (string.IsNullOrEmpty(publicKey) || string.IsNullOrEmpty(privateKey) || string.IsNullOrEmpty(subject))
            {
                _logger.LogWarning("[Push] VAPID settings are not configured. Push notifications will not be sent.");
                return;
            }

            var webPushClient = new WebPushClient();
            var vapidDetails = new VapidDetails(subject, publicKey, privateKey);

            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                title,
                body = message,
                icon = "/icons/icon-192x192.png",
                badge = "/icons/icon-192x192.png",
                url = "/Notification"
            });

            int successCount = 0;
            int failCount = 0;

            foreach (var sub in subscriptions)
            {
                try
                {
                    _logger.LogInformation("[Push] Sending to user {UserId}, endpoint: {Endpoint}", sub.UserId, sub.Endpoint[..Math.Min(60, sub.Endpoint.Length)] + "...");
                    var pushSubscription = new WebPush.PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth);
                    await webPushClient.SendNotificationAsync(pushSubscription, payload, vapidDetails);
                    successCount++;
                    _logger.LogInformation("[Push] Successfully sent to user {UserId}", sub.UserId);
                }
                catch (WebPushException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Gone || ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _logger.LogInformation("[Push] Subscription expired for user {UserId} (HTTP {Status}), marking passive", sub.UserId, (int)ex.StatusCode);
                    sub.Status = DataStatus.Passive;
                    sub.PassiveDate = TTDateTime.Now;
                    failCount++;
                }
                catch (WebPushException ex)
                {
                    _logger.LogError(ex, "[Push] WebPush error for user {UserId}. HTTP {Status}: {Message}", sub.UserId, (int)ex.StatusCode, ex.Message);
                    failCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[Push] Unexpected error sending to user {UserId}: {Message}", sub.UserId, ex.Message);
                    failCount++;
                }
            }

            _logger.LogInformation("[Push] Push batch complete. Success: {Success}, Failed: {Failed}", successCount, failCount);
            await _context.SaveChangesAsync();
        }
    }
}

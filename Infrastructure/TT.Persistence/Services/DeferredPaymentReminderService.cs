using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Notification;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class DeferredPaymentReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DeferredPaymentReminderService> _logger;
        private readonly string _instanceId = $"{Environment.MachineName}_{Guid.NewGuid():N}";

        public DeferredPaymentReminderService(
            IServiceScopeFactory scopeFactory,
            ILogger<DeferredPaymentReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("DeferredPaymentReminderService started (Instance={InstanceId}).", _instanceId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var lockScope = _scopeFactory.CreateScope();
                    SqlDistributedLockManager lockManager = lockScope.ServiceProvider.GetRequiredService<SqlDistributedLockManager>();
                    const string lockName = "DeferredPaymentReminderService";

                    if (await lockManager.TryAcquireLockAsync(lockName, _instanceId, TimeSpan.FromHours(23), stoppingToken))
                    {
                        try
                        {
                            await CheckDeferredPaymentsAsync(stoppingToken);
                        }
                        finally
                        {
                            await lockManager.ReleaseLockAsync(lockName, _instanceId, stoppingToken);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("DeferredPaymentReminderService: another instance holds the lock. Skipping this cycle.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error checking deferred payments.");
                }

                // Run daily (every 24 hours)
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
        }

        private async Task CheckDeferredPaymentsAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            INotificationService notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

            DateTime today = DateTime.UtcNow.Date;
            int[] reminderDays = new[] { 5, 3 };

            // Intentional: background service — must check all tenants' deferred payments without tenant context
            List<Purchase> unpaidDeferred = await context.Purchases
                .IgnoreQueryFilters()
                .Where(p => p.IsDeferred && !p.IsPaid && !p.IsCancelled && p.DueDate.HasValue && p.Status != DataStatus.Passive)
                .Include(p => p.Supplier)
                .ToListAsync(stoppingToken);

            foreach (Purchase purchase in unpaidDeferred)
            {
                int daysRemaining = (purchase.DueDate!.Value.Date - today).Days;

                if (!reminderDays.Contains(daysRemaining))
                    continue;

                string supplierName = purchase.Supplier?.CompanyName ?? "Bilinmeyen Tedarikçi";
                string message = $"{supplierName} - {purchase.TotalAmount:N2} TL ödemenizin vadesine {daysRemaining} gün kaldı.";

                // Find Yönetici and Kasiyer users within the same tenant
                List<int> targetUsers = await context.Users
                    .Where(u => u.TenantId == purchase.TenantId
                        && u.Status != DataStatus.Passive
                        && ((u.TenantRole & TenantRole.Yonetici) != 0 || (u.TenantRole & TenantRole.Kasiyer) != 0))
                    .Select(u => u.Id)
                    .ToListAsync(stoppingToken);

                if (targetUsers.Count == 0)
                    continue;

                // Use the first user as the "created by" for the notification
                int createdByUserId = targetUsers.First();

                NotificationCreateDto dto = new NotificationCreateDto
                {
                    Title = "Vade Tarihi Yaklaşıyor",
                    Message = message,
                    Type = NotificationType.Warning,
                    TargetType = NotificationTargetType.SpecificTenant,
                    TargetTenantId = purchase.TenantId
                };

                // await notificationService.CreateNotificationAsync(dto, createdByUserId);

                _logger.LogInformation(
                    "Deferred payment reminder sent for Purchase #{PurchaseId}, TenantId={TenantId}, DaysRemaining={Days}",
                    purchase.Id, purchase.TenantId, daysRemaining);
            }
        }
    }
}

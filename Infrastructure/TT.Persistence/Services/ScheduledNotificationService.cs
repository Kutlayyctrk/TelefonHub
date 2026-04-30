using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class ScheduledNotificationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ScheduledNotificationService> _logger;
        private readonly string _instanceId = $"{Environment.MachineName}_{Guid.NewGuid():N}";

        // Turkey Time Zone (UTC+3)
        private static readonly TimeZoneInfo TurkeyTz = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");

        public ScheduledNotificationService(
            IServiceScopeFactory scopeFactory,
            ILogger<ScheduledNotificationService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ScheduledNotificationService started (Instance={InstanceId}).", _instanceId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var lockScope = _scopeFactory.CreateScope();
                    ISqlDistributedLockManager lockManager = lockScope.ServiceProvider.GetRequiredService<ISqlDistributedLockManager>();
                    const string lockName = "ScheduledNotificationService";

                    if (await lockManager.TryAcquireLockAsync(lockName, _instanceId, TimeSpan.FromMinutes(10), stoppingToken))
                    {
                        try
                        {
                            await RunScheduledChecksAsync(stoppingToken);
                        }
                        finally
                        {
                            await lockManager.ReleaseLockAsync(lockName, _instanceId, stoppingToken);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("ScheduledNotificationService: another instance holds the lock. Skipping this cycle.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in ScheduledNotificationService.");
                }

                // Check every 15 minutes
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }

        private async Task RunScheduledChecksAsync(CancellationToken stoppingToken)
        {
            DateTime nowTurkey = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TurkeyTz);
            int hour = nowTurkey.Hour;
            int minute = nowTurkey.Minute;

            using var scope = _scopeFactory.CreateScope();
            AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            IAutoNotificationService autoNotification = scope.ServiceProvider.GetRequiredService<IAutoNotificationService>();

            // Get active tenant IDs (non-expired)
            // Intentional: background service — must check all tenants without tenant context
            List<int> activeTenantIds = await context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.Status != DataStatus.Passive)
                .Where(t =>
                    (t.Plan == SubscriptionPlan.Trial && t.TrialEndDate > DateTime.UtcNow)
                    || (t.Plan != SubscriptionPlan.Trial && t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value > DateTime.UtcNow))
                .Select(t => t.Id)
                .ToListAsync(stoppingToken);

            // 14:00 TR — Satýþ fiyatý eksik ürünler (günlük)
            if (hour == 14 && minute < 15)
            {
                await SendMissingSalePriceNotificationsAsync(context, autoNotification, activeTenantIds, stoppingToken);
            }

            // 17:00 TR — Günlük/aylýk hedef bildirimleri
            if (hour == 17 && minute < 15)
            {
                await SendDailyTargetNotificationsAsync(context, autoNotification, activeTenantIds, stoppingToken);
            }

            // 22:00 TR — Günlük ciro bildirimi
            if (hour == 22 && minute < 15)
            {
                await SendDailyRevenueNotificationsAsync(autoNotification, activeTenantIds, stoppingToken);
            }

            // Ayýn 25'i, 13:00 TR — Aylýk hedef + rapor hatýrlatmasý
            if (nowTurkey.Day == 25 && hour == 13 && minute < 15)
            {
                await SendMonthlyTargetNotificationsAsync(context, autoNotification, activeTenantIds, stoppingToken);
            }

            // Ayýn son günü, 13:00 TR — Aylýk rapor hatýrlatmasý
            if (nowTurkey.Day == DateTime.DaysInMonth(nowTurkey.Year, nowTurkey.Month) && hour == 13 && minute < 15)
            {
                await SendMonthlyReportReminderAsync(autoNotification, activeTenantIds, stoppingToken);
            }
        }

        private async Task SendDailyRevenueNotificationsAsync(
            IAutoNotificationService autoNotification,
            List<int> tenantIds,
            CancellationToken stoppingToken)
        {
            foreach (int tenantId in tenantIds)
            {
                if (stoppingToken.IsCancellationRequested) break;

                await autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                    "G\u00fcnl\u00fck Ciro",
                    "G\u00fcnl\u00fck gelirinizi incelediniz mi? T\u0131klay\u0131n ve g\u00fcnl\u00fck ciro detaylar\u0131n\u0131z\u0131 g\u00f6r\u00fcn.",
                    NotificationType.Info,
                    "/Home/DailyRevenue");
            }

            _logger.LogInformation("Daily revenue reminders sent to {Count} tenants.", tenantIds.Count);
        }

        private async Task SendDailyTargetNotificationsAsync(
            AppDbContext context,
            IAutoNotificationService autoNotification,
            List<int> tenantIds,
            CancellationToken stoppingToken)
        {
            foreach (int tenantId in tenantIds)
            {
                if (stoppingToken.IsCancellationRequested) break;

                // SatisPersoneli'ne gunluk hedef hatirlatmasi
                await autoNotification.SendToRoleAsync(tenantId, TenantRole.SatisPersoneli,
                    "G\u00fcnl\u00fck Hedef Durumu",
                    "G\u00fcnl\u00fck hedefinizin durumunu kontrol edin!",
                    NotificationType.Info,
                    "/Home/DailyRevenue");

                // Yonetici'ye magaza hedef hatirlatmasi
                await autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                    "Ma\u011faza G\u00fcnl\u00fck Hedef",
                    "Ma\u011faza g\u00fcnl\u00fck hedef durumunu kontrol edin!",
                    NotificationType.Info,
                    "/Home/DailyRevenue");
            }

            _logger.LogInformation("Daily target reminders sent to {Count} tenants.", tenantIds.Count);
        }

        private async Task SendMonthlyTargetNotificationsAsync(
            AppDbContext context,
            IAutoNotificationService autoNotification,
            List<int> tenantIds,
            CancellationToken stoppingToken)
        {
            foreach (int tenantId in tenantIds)
            {
                if (stoppingToken.IsCancellationRequested) break;

                // SatisPersoneli'ne aylik hedef hatirlatmasi
                await autoNotification.SendToRoleAsync(tenantId, TenantRole.SatisPersoneli,
                    "Ayl\u0131k Hedef Durumu",
                    "Ay sonuna yakla\u015f\u0131l\u0131yor! Ayl\u0131k hedefinizin durumunu kontrol edin.",
                    NotificationType.Info,
                    "/Target");

                // Yonetici'ye magaza aylik hedef hatirlatmasi
                await autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                    "Ma\u011faza Ayl\u0131k Hedef",
                    "Ay sonuna yakla\u015f\u0131l\u0131yor! Ma\u011faza ayl\u0131k hedef durumunu kontrol edin.",
                    NotificationType.Info,
                    "/Target");
            }

            _logger.LogInformation("Monthly target reminders sent to {Count} tenants.", tenantIds.Count);
        }

        private async Task SendMonthlyReportReminderAsync(
            IAutoNotificationService autoNotification,
            List<int> tenantIds,
            CancellationToken stoppingToken)
        {
            foreach (int tenantId in tenantIds)
            {
                if (stoppingToken.IsCancellationRequested) break;

                await autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                    "Ayl\u0131k Raporlar",
                    "Ayl\u0131k raporlar\u0131n\u0131z\u0131 incelediniz mi? T\u0131klay\u0131n ve ayl\u0131k performans\u0131n\u0131z\u0131 g\u00f6r\u00fcn.",
                    NotificationType.Info,
                    "/Report");
            }

            _logger.LogInformation("Monthly report reminders sent to {Count} tenants.", tenantIds.Count);
        }

        private async Task SendMissingSalePriceNotificationsAsync(
            AppDbContext context,
            IAutoNotificationService autoNotification,
            List<int> tenantIds,
            CancellationToken stoppingToken)
        {
            foreach (int tenantId in tenantIds)
            {
                if (stoppingToken.IsCancellationRequested) break;

                // Accessory'lerde SalePrice == 0 olan ürünler
                int missingAccessoryCount = await context.Set<Accessory>()
                    .Where(a => a.TenantId == tenantId && a.Status != DataStatus.Passive && a.SalePrice == 0 && a.StockQuantity > 0)
                    .CountAsync(stoppingToken);

                // Part'larda SalePrice == 0 olan ürünler
                int missingPartCount = await context.Set<Part>()
                    .Where(p => p.TenantId == tenantId && p.Status != DataStatus.Passive && p.SalePrice == 0 && p.StockQuantity > 0)
                    .CountAsync(stoppingToken);

                int totalMissing = missingAccessoryCount + missingPartCount;

                if (totalMissing > 0)
                {
                    await autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici | TenantRole.Kasiyer,
                        "Sat\u0131\u015f Fiyat\u0131 Eksik \u00dcr\u00fcnler",
                        $"Stokta sat\u0131\u015f fiyat\u0131 belirlenmemi\u015f {totalMissing} \u00fcr\u00fcn bulunmaktad\u0131r. L\u00fctfen fiyatlar\u0131n\u0131 g\u00fcncelleyin.",
                        NotificationType.Warning,
                        "/Accessory");
                }
            }

            _logger.LogInformation("Missing sale price notifications checked for {Count} tenants.", tenantIds.Count);
        }
    }
}

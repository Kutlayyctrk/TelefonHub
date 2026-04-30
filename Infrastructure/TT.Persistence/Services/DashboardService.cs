using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Dashboard;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;
using System.Globalization;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Utilities;

namespace TT.Persistence.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;
        private readonly ISubscriptionService _subscriptionService;

        public DashboardService(AppDbContext context, ISubscriptionService subscriptionService)
        {
            _context = context;
            _subscriptionService = subscriptionService;
        }

        public async Task<DashboardSummaryDto> GetSummaryAsync(int tenantId)
        {
            DateTime nowTurkish = TTDateTime.Now;
            DateTime thisMonthStart = new DateTime(nowTurkish.Year, nowTurkish.Month, 1, 0, 0, 0);
            DateTime lastMonthStart = thisMonthStart.AddMonths(-1);
            DateTime todayStart = TTDateTime.Today;

            // Basic Counts
            int activeRepairs = await _context.Repairs.CountAsync(r => 
                r.RepairStatus == RepairStatus.Pending || 
                r.RepairStatus == RepairStatus.BeingRepaired);

            int lowStockParts = await _context.Parts.CountAsync(p =>
                p.MinStockLevel >= 0 && ((p.MinStockLevel > 0 && p.StockQuantity <= p.MinStockLevel) || p.StockQuantity == 0));
            int lowStockAccessories = await _context.Accessories.CountAsync(a =>
                a.MinStockLevel >= 0 && ((a.MinStockLevel > 0 && a.StockQuantity <= a.MinStockLevel) || a.StockQuantity == 0));
            int devicesForSale = await _context.Devices.CountAsync(d => !d.IsSold);

            // Revenue Calculations (Aggregated)
            // 1. Repair Revenue: based on payment date (revenue recognition = when paid)
            // KDV ve Komisyon dahili düşümlerdir, gelire eklenmez
            var thisMonthRepairRevenue = await _context.Repairs
                .Where(r => r.PaymentStatus != PaymentStatus.Unpaid &&
                    r.RepairStatus != RepairStatus.Cancelled &&
                    (
                        (r.PaymentDate.HasValue && r.PaymentDate >= thisMonthStart) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate >= thisMonthStart)
                    ))
                .SumAsync(r => (decimal?) r.RepairPrice) ?? 0;

            var lastMonthRepairRevenue = await _context.Repairs
                .Where(r => r.PaymentStatus != PaymentStatus.Unpaid &&
                    r.RepairStatus != RepairStatus.Cancelled &&
                    (
                        (r.PaymentDate.HasValue && r.PaymentDate >= lastMonthStart && r.PaymentDate < thisMonthStart) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate >= lastMonthStart && r.CompletedDate < thisMonthStart)
                    ))
                .SumAsync(r => (decimal?) r.RepairPrice) ?? 0;

            // Repair part cost (for RevenueParts calculation)
            var thisMonthRepairPartCost = await _context.Repairs
                .Where(r => r.PaymentStatus != PaymentStatus.Unpaid &&
                    r.RepairStatus != RepairStatus.Cancelled &&
                    (
                        (r.PaymentDate.HasValue && r.PaymentDate >= thisMonthStart) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate >= thisMonthStart)
                    ))
                .SumAsync(r => (decimal?)r.TotalCost) ?? 0;

            // 2. Accessory Revenue (from Sale table - accurate per-transaction data)
            var thisMonthAccessoryRevenue = await _context.Sales
                .Where(s => !s.IsCancelled && s.CreatedDate >= thisMonthStart)
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory"))
                .SumAsync(si => (decimal?)(si.UnitPrice * si.Quantity)) ?? 0;

            var lastMonthAccessoryRevenue = await _context.Sales
                .Where(s => !s.IsCancelled && s.CreatedDate >= lastMonthStart && s.CreatedDate < thisMonthStart)
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory"))
                .SumAsync(si => (decimal?)(si.UnitPrice * si.Quantity)) ?? 0;

            // 3. Device Revenue (from Sale table + legacy devices, deduplicated)
            var thisMonthDeviceSaleItems = await _context.Sales
                .Where(s => !s.IsCancelled && s.CreatedDate >= thisMonthStart)
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device"))
                .ToListAsync();
            HashSet<int> thisMonthDeviceIdsInSales = thisMonthDeviceSaleItems.Select(si => si.ItemId).ToHashSet();

            var thisMonthDeviceRevenueFromSales = thisMonthDeviceSaleItems.Sum(si => si.UnitPrice * si.Quantity);
            // KDV ve Komisyon dahili düşümlerdir, gelire eklenmez
            // Legacy devices not in Sale table
            var thisMonthLegacyDeviceRevenue = await _context.Devices
                .Where(d => d.IsSold && d.SoldDate >= thisMonthStart && !thisMonthDeviceIdsInSales.Contains(d.Id))
                .SumAsync(d => (decimal?) d.SalePrice) ?? 0;
            var thisMonthDeviceRevenue = thisMonthDeviceRevenueFromSales + thisMonthLegacyDeviceRevenue;

            var lastMonthDeviceSaleItems = await _context.Sales
                .Where(s => !s.IsCancelled && s.CreatedDate >= lastMonthStart && s.CreatedDate < thisMonthStart)
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device"))
                .ToListAsync();
            HashSet<int> lastMonthDeviceIdsInSales = lastMonthDeviceSaleItems.Select(si => si.ItemId).ToHashSet();
            var lastMonthDeviceRevenueFromSales = lastMonthDeviceSaleItems.Sum(si => si.UnitPrice * si.Quantity);
            var lastMonthLegacyDeviceRevenue = await _context.Devices
                .Where(d => d.IsSold && d.SoldDate >= lastMonthStart && d.SoldDate < thisMonthStart && !lastMonthDeviceIdsInSales.Contains(d.Id))
                .SumAsync(d => (decimal?) d.SalePrice) ?? 0;
            var lastMonthDeviceRevenue = lastMonthDeviceRevenueFromSales + lastMonthLegacyDeviceRevenue;

            decimal thisMonthTotal = thisMonthRepairRevenue + thisMonthAccessoryRevenue + thisMonthDeviceRevenue;
            decimal lastMonthTotal = lastMonthRepairRevenue + lastMonthAccessoryRevenue + lastMonthDeviceRevenue;

            decimal revenueTrend = lastMonthTotal > 0
                ? Math.Round((thisMonthTotal - lastMonthTotal) / lastMonthTotal * 100, 1)
                : (thisMonthTotal > 0 ? 100 : 0);

            // Repair Count Trends
            int repairsThisMonth = await _context.Repairs.CountAsync(r => r.CreatedDate >= thisMonthStart);
            int repairsLastMonth = await _context.Repairs.CountAsync(r => r.CreatedDate >= lastMonthStart && r.CreatedDate < thisMonthStart);
            decimal repairsTrend = repairsLastMonth > 0
                ? Math.Round((decimal)(repairsThisMonth - repairsLastMonth) / repairsLastMonth * 100, 1)
                : (repairsThisMonth > 0 ? 100 : 0);

            // Sold Devices Trends
            int soldDevicesThisMonth = await _context.Devices.CountAsync(d => d.IsSold && d.SoldDate >= thisMonthStart);
            int soldDevicesLastMonth = await _context.Devices.CountAsync(d => d.IsSold && d.SoldDate >= lastMonthStart && d.SoldDate < thisMonthStart);
            decimal devicesTrend = soldDevicesLastMonth > 0
                ? Math.Round((decimal)(soldDevicesThisMonth - soldDevicesLastMonth) / soldDevicesLastMonth * 100, 1)
                : (soldDevicesThisMonth > 0 ? 100 : 0);

            // Chart Data (6 Months)
            List<string> chartLabels = new();
            List<int> chartCounts = new();
            CultureInfo trCulture = new CultureInfo("tr-TR");
            for (int i = 5; i >= 0; i--)
            {
                DateTime mStart = thisMonthStart.AddMonths(-i);
                DateTime mEnd = mStart.AddMonths(1);
                chartLabels.Add(mStart.ToString("MMM", trCulture));
                chartCounts.Add(await _context.Repairs.CountAsync(r => r.CreatedDate >= mStart && r.CreatedDate < mEnd));
            }

            // Alerts
            int pendingPayments = await _context.Repairs.CountAsync(r => r.PaymentStatus == PaymentStatus.Unpaid && r.RepairStatus != RepairStatus.Delivered);
            int undeliveredRepairs = await _context.Repairs.CountAsync(r => r.RepairStatus == RepairStatus.Repaired && r.RepairStatus != RepairStatus.Delivered);

            // Daily Stats
            var dailyRepairRev = await _context.Repairs
                .Where(r => r.PaymentStatus != PaymentStatus.Unpaid &&
                    r.RepairStatus != RepairStatus.Cancelled &&
                    (
                        (r.PaymentDate.HasValue && r.PaymentDate >= todayStart) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate >= todayStart)
                    ))
                .SumAsync(r => (decimal?) r.RepairPrice) ?? 0;

            // Daily accessory revenue from Sale table (accurate per-day data)
            var dailySales = await _context.Sales
                .Where(s => !s.IsCancelled && s.CreatedDate >= todayStart)
                .Include(s => s.SaleItems)
                .ToListAsync();

            var dailyAccRev = dailySales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory"))
                .Sum(si => si.UnitPrice * si.Quantity);

            // Daily device revenue from Sale table + legacy devices
            var dailyDeviceRevFromSales = dailySales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device"))
                .Sum(si => si.UnitPrice * si.Quantity);

            // Legacy device sales (not through Sale table)
            HashSet<int> deviceIdsInDailySales = dailySales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device").Select(si => si.ItemId))
                .ToHashSet();
            var dailyLegacyDeviceRev = await _context.Devices
                .Where(d => d.IsSold && d.SoldDate >= todayStart && !deviceIdsInDailySales.Contains(d.Id))
                .SumAsync(d => (decimal?) d.SalePrice) ?? 0;

            var dailyDeviceRev = dailyDeviceRevFromSales + dailyLegacyDeviceRev;

            int dailyAccSold = dailySales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory"))
                .Sum(si => si.Quantity);

            // SLA Alerts (Delivery deadline only)
            DateTime deliveryCutoff = nowTurkish.AddHours(2);
            int upcomingDeliveries = await _context.Repairs.CountAsync(r =>
                r.RepairStatus != RepairStatus.Delivered &&
                r.RepairStatus != RepairStatus.Repaired &&
                r.RepairStatus != RepairStatus.Cancelled &&
                r.DeliveryDeadline != DateTime.MinValue &&
                r.DeliveryDeadline <= deliveryCutoff);

            // Upcoming Deferred Payments (within 7 days)
            DateTime paymentEndDate = todayStart.AddDays(7);
            int upcomingPaymentsCount = await _context.Purchases.CountAsync(p =>
                p.IsDeferred &&
                !p.IsPaid &&
                p.DueDate.HasValue &&
                p.DueDate.Value.Date <= paymentEndDate);

            // Missing Data (only count items that are still in stock)
            int missingPriceParts = await _context.Parts.CountAsync(p => p.SalePrice <= 0 && p.StockQuantity > 0);
            int missingPriceAccessories = await _context.Accessories.CountAsync(a => a.SalePrice <= 0 && a.StockQuantity > 0);
            int missingPriceDevices = await _context.Devices.CountAsync(d => d.SalePrice <= 0 && !d.IsSold);

            // Subscription Info
            int? daysRemaining = null;
            bool isTrial = false;
            var subInfo = await _subscriptionService.GetSubscriptionInfoAsync(tenantId);
            if (subInfo != null)
            {
                isTrial = subInfo.Plan == SubscriptionPlan.Trial;
                DateTime? expiry = isTrial ? subInfo.TrialEndDate : subInfo.SubscriptionEndDate;
                if (expiry.HasValue)
                {
                    daysRemaining = (int)Math.Ceiling((expiry.Value - nowTurkish).TotalDays);
                    if (daysRemaining > 3) daysRemaining = null; // Only show alert if <= 3 days
                    else if (daysRemaining < 0) daysRemaining = 0;
                }
            }

            // Recent Items
            var recentRepairs = await _context.Repairs
                .OrderByDescending(r => r.CreatedDate)
                .Take(4)
                .Select(r => new DashboardRecentRepairDto
                {
                    Id = r.Id,
                    CustomerName = r.Customer != null ? r.Customer.FullName : "Bilinmeyen Müşteri",
                    DeviceBrandName = r.DeviceBrand != null ? r.DeviceBrand.Name : "Belirsiz Marka",
                    DeviceModelName = r.DeviceModel != null ? r.DeviceModel.Name : "-",
                    FaultDescription = r.FaultDescription,
                    RepairStatus = r.RepairStatus.ToString(),
                    CreatedDate = r.CreatedDate
                }).ToListAsync();

            var recentAccessorySales = await _context.Sales
                .OrderByDescending(s => s.CreatedDate)
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory"))
                .Take(4)
                .Select(si => new DashboardRecentAccessorySaleDto
                {
                    Id = si.ItemId,
                    AccessoryName = si.ItemName,
                    TotalSoldQuantity = si.Quantity,
                    SalePrice = si.UnitPrice,
                }).ToListAsync();

            // Pending Approvals
            int pendingSaleCancellations = await _context.Sales.CountAsync(s => s.IsCancellationPending);
            int pendingWasteRequests = await _context.WasteRecords.CountAsync(w => w.WasteStatus == TT.Domain.Enums.WasteStatus.PendingApproval);

            return new DashboardSummaryDto
            {
                ActiveRepairs = activeRepairs,
                LowStockParts = lowStockParts,
                LowStockAccessories = lowStockAccessories,
                DevicesForSale = devicesForSale,
                MonthlyRevenue = thisMonthTotal,
                RevenueTrendPercent = revenueTrend,
                RepairsTrendPercent = repairsTrend,
                DevicesTrendPercent = devicesTrend,
                SoldDevicesThisMonth = soldDevicesThisMonth,
                ChartLabels = chartLabels,
                ChartRepairCounts = chartCounts,
                RevenueRepair = thisMonthRepairRevenue,
                RevenueParts = thisMonthRepairPartCost,
                RevenueAccessories = thisMonthAccessoryRevenue,
                RevenueSecondHand = thisMonthDeviceRevenue,
                PendingPayments = pendingPayments,
                UndeliveredRepairs = undeliveredRepairs,
                DailyRevenue = dailyRepairRev + dailyAccRev + dailyDeviceRev,
                DailyAccessoriesSold = dailyAccSold,
                UpcomingPaymentsCount = upcomingPaymentsCount,
                UpcomingDeliveriesCount = upcomingDeliveries,
                MissingPriceCount = missingPriceParts + missingPriceAccessories + missingPriceDevices,
                MissingPriceParts = missingPriceParts,
                MissingPriceAccessories = missingPriceAccessories,
                MissingPriceDevices = missingPriceDevices,
                SubscriptionDaysRemaining = daysRemaining,
                IsTrialSubscription = isTrial,
                PendingSaleCancellations = pendingSaleCancellations,
                PendingWasteRequests = pendingWasteRequests,
                RecentRepairs = recentRepairs,
                RecentAccessorySales = recentAccessorySales
            };
        }
    }
}

using TT.Application.Services;
using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class DashboardViewModel
    {
        public DailyTargetDto? DailyTarget { get; set; }
        public int CurrentUserId { get; set; }

        public int ActiveRepairs { get; set; }
        public int LowStockParts { get; set; }
        public int LowStockAccessories { get; set; }
        public int DevicesForSale { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal RevenueTrendPercent { get; set; }
        public decimal RepairsTrendPercent { get; set; }
        public decimal DevicesTrendPercent { get; set; }
        public int SoldDevicesThisMonth { get; set; }

        // Chart data — last 6 months
        public List<string> ChartLabels { get; set; } = new List<string>();
        public List<int> ChartRepairCounts { get; set; } = new List<int>();

        // Revenue breakdown
        public decimal RevenueRepair { get; set; }
        public decimal RevenueParts { get; set; }
        public decimal RevenueSecondHand { get; set; }
        public decimal RevenueAccessories { get; set; }

        // Alert counts
        public int PendingPayments { get; set; }
        public int UndeliveredRepairs { get; set; }

        // Recent repairs (timeline)
        public IEnumerable<DashboardRecentRepair> RecentRepairs { get; set; } = [];

        // Recent accessory sales (timeline)
        public IEnumerable<DashboardRecentAccessorySale> RecentAccessorySales { get; set; } = [];

        // Upcoming deferred payments
        public int UpcomingPaymentsCount { get; set; }

        // Kasiyer-specific
        public decimal DailyRevenue { get; set; }
        public int DailyAccessoriesSold { get; set; }
        public int PendingRepairsCount { get; set; }

        // Dikkat Edilmesi Gerekenler widget
        public int UpcomingDeliveriesCount { get; set; }
        public int? SubscriptionDaysRemaining { get; set; }
        public bool IsTrialSubscription { get; set; }
        public int MissingPriceCount { get; set; }
        public int MissingPriceParts { get; set; }
        public int MissingPriceAccessories { get; set; }
        public int MissingPriceDevices { get; set; }
        
        public int PendingSaleCancellations { get; set; }
        public int PendingWasteRequests { get; set; }
        public int PendingTodoCount { get; set; }
    }
}

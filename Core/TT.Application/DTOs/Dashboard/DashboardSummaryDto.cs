using System;
using System.Collections.Generic;

namespace TT.Application.DTOs.Dashboard
{
    public class DashboardSummaryDto
    {
        public int ActiveRepairs { get; set; }
        public int LowStockParts { get; set; }
        public int LowStockAccessories { get; set; }
        public int DevicesForSale { get; set; }
        
        public decimal MonthlyRevenue { get; set; }
        public decimal RevenueTrendPercent { get; set; }
        public decimal RepairsTrendPercent { get; set; }
        public decimal DevicesTrendPercent { get; set; }
        public int SoldDevicesThisMonth { get; set; }
        
        public List<string> ChartLabels { get; set; } = new();
        public List<int> ChartRepairCounts { get; set; } = new();
        
        public decimal RevenueRepair { get; set; }
        public decimal RevenueParts { get; set; }
        public decimal RevenueSecondHand { get; set; }
        public decimal RevenueAccessories { get; set; }
        
        public int PendingPayments { get; set; }
        public int UndeliveredRepairs { get; set; }
        
        public decimal DailyRevenue { get; set; }
        public int DailyAccessoriesSold { get; set; }
        
        public int UpcomingPaymentsCount { get; set; }
        public int UpcomingDeliveriesCount { get; set; }
        
        public int MissingPriceCount { get; set; }
        public int MissingPriceParts { get; set; }
        public int MissingPriceAccessories { get; set; }
        public int MissingPriceDevices { get; set; }
        
        public int? SubscriptionDaysRemaining { get; set; }
        public bool IsTrialSubscription { get; set; }
        
        public int PendingSaleCancellations { get; set; }
        public int PendingWasteRequests { get; set; }
        
        public List<DashboardRecentRepairDto> RecentRepairs { get; set; } = new();
        public List<DashboardRecentAccessorySaleDto> RecentAccessorySales { get; set; } = new();
    }

    public class DashboardRecentRepairDto
    {
        public int Id { get; set; }
        public string? CustomerName { get; set; }
        public string? DeviceBrandName { get; set; }
        public string? DeviceModelName { get; set; }
        public string? FaultDescription { get; set; }
        public string? RepairStatus { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class DashboardRecentAccessorySaleDto
    {
        public int Id { get; set; }
        public string? AccessoryName { get; set; }
        public int TotalSoldQuantity { get; set; }
        public decimal SalePrice { get; set; }
        public DateTime? LastSoldDate { get; set; }
    }
}

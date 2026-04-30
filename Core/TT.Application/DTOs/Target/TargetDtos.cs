using TT.Domain.Enums;

namespace TT.Application.Services
{
    public class TargetPageDto
    {
        public int Month { get; set; }
        public int Year { get; set; }

        // Store-wide target
        public MonthlyTargetDto? StoreTarget { get; set; }

        // Per-staff targets + actuals
        public List<StaffTargetRowDto> StaffRows { get; set; } = new();

        // Store-wide actuals
        public StoreActualsDto Actuals { get; set; } = new();

        // Primary tracking metric from store-wide target ("Gelir" or "NetKar")
        public string PrimaryMetric { get; set; } = "Gelir";

        // Previous month's store-wide target (used for auto-calc, null if not set)
        public MonthlyTargetDto? PrevStoreTarget { get; set; }

        // The actual month/year the PrevStoreTarget belongs to (may differ from prev month if searching backwards)
        public int PrevRefMonth { get; set; }
        public int PrevRefYear { get; set; }
    }

    public class MonthlyTargetDto
    {
        public int? Id { get; set; }
        public int? StaffId { get; set; }
        public decimal RevenueTarget { get; set; }
        public decimal ProfitTarget { get; set; }
        public int DeviceSalesTarget { get; set; }
        public int AccessorySalesTarget { get; set; }
        public string PrimaryMetric { get; set; } = "Gelir";
    }

    public class StaffTargetRowDto
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? StaffNumber { get; set; }
        public TenantRole TenantRole { get; set; }

        // Target (may be null if not set)
        public MonthlyTargetDto? Target { get; set; }

        // Actuals
        public decimal Revenue { get; set; }
        public decimal Profit { get; set; }
        public int DeviceSales { get; set; }
        public int AccessorySales { get; set; }
    }

    public class StoreActualsDto
    {
        public decimal Revenue { get; set; }
        public decimal Profit { get; set; }
        public int DeviceSales { get; set; }
        public int AccessorySales { get; set; }
    }

    public class SaveTargetRequestDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int? StaffId { get; set; } // null = store-wide
        public decimal RevenueTarget { get; set; }
        public decimal ProfitTarget { get; set; }
        public int DeviceSalesTarget { get; set; }
        public int AccessorySalesTarget { get; set; }
        public string? PrimaryMetric { get; set; }
    }

    public class DailyTargetDto
    {
        public List<StaffDailyTargetRowDto> StaffRows { get; set; } = new();
        public DailyTargetMetricsDto StoreSummary { get; set; } = new();
        public string PrimaryMetric { get; set; } = "Gelir";
    }

    public class StaffDailyTargetRowDto
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? StaffNumber { get; set; }
        public TenantRole TenantRole { get; set; }
        public bool HasTarget { get; set; }
        public DailyTargetMetricsDto Metrics { get; set; } = new();
    }

    public class DailyTargetMetricsDto
    {
        public bool HasTarget { get; set; }

        // Revenue
        public decimal RevenueTodayTarget { get; set; }
        public decimal RevenueTodayActual { get; set; }
        public decimal RevenueDiff { get; set; }

        // Net Profit
        public decimal NetProfitTodayTarget { get; set; }
        public decimal NetProfitTodayActual { get; set; }
        public decimal NetProfitDiff { get; set; }

        // Device count
        public int DeviceTodayTarget { get; set; }
        public int DeviceTodayActual { get; set; }
        public int DeviceDiff { get; set; }

        // Accessory count
        public int AccessoryTodayTarget { get; set; }
        public int AccessoryTodayActual { get; set; }
        public int AccessoryDiff { get; set; }
    }
}

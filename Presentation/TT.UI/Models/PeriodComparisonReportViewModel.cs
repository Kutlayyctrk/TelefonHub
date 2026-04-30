namespace TT.UI.Models
{
    public class PeriodComparisonReportViewModel
    {
        public DateTime Period1Start { get; set; }
        public DateTime Period1End { get; set; }
        public DateTime Period2Start { get; set; }
        public DateTime Period2End { get; set; }

        public PeriodMetrics Period1 { get; set; } = new();
        public PeriodMetrics Period2 { get; set; } = new();

        public bool HasData { get; set; }
    }

    public class PeriodMetrics
    {
        // Genel
        public decimal TotalRevenue { get; set; }
        public decimal TotalProfit { get; set; }

        // 2. El Cihaz
        public int SecondHandDeviceSalesCount { get; set; }
        public decimal SecondHandDeviceRevenue { get; set; }
        public decimal SecondHandDeviceProfit { get; set; }

        // Sýfýr Cihaz
        public int NewDeviceSalesCount { get; set; }
        public decimal NewDeviceRevenue { get; set; }
        public decimal NewDeviceProfit { get; set; }

        // Tamir
        public int RepairCount { get; set; }
        public decimal RepairRevenue { get; set; }
        public decimal RepairProfit { get; set; }

        // Aksesuar
        public int AccessorySalesCount { get; set; }
        public decimal AccessoryRevenue { get; set; }
        public decimal AccessoryProfit { get; set; }
    }
}

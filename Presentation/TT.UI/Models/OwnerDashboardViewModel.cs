using System.Collections.Generic;

namespace TT.UI.Models
{
    public class OwnerDashboardViewModel
    {
        // Consolidated Totals
        public int TotalActiveRepairs { get; set; }
        public int TotalLowStock { get; set; }
        public decimal TotalDailyRevenue { get; set; }
        public decimal TotalUpcomingPayments { get; set; }

        // Per-Branch Data
        public List<OwnerBranchViewModel> Branches { get; set; } = new();

        // Monthly Revenue Chart Data
        public List<string> ChartLabels { get; set; } = new(); // Day labels for current month
        public List<OwnerBranchChartData> BranchChartData { get; set; } = new();
    }

    public class OwnerBranchViewModel
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public string BranchColor { get; set; } = "#6366f1";
        public int ActiveRepairsCount { get; set; }
        public int LowStockCount { get; set; }
        public decimal DailyRevenue { get; set; }
        public decimal UpcomingPaymentsTotal { get; set; }
        public bool ManagerCanViewProfit { get; set; }
    }

    public class OwnerBranchChartData
    {
        public string CompanyName { get; set; } = "";
        public string Color { get; set; } = "#6366f1";
        public List<decimal> DailyRevenues { get; set; } = new();
    }
}

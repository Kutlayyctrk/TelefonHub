namespace TT.Application.Services
{
    public class OwnerDashboardDto
    {
        public int TotalActiveRepairs { get; set; }
        public int TotalLowStock { get; set; }
        public decimal TotalDailyRevenue { get; set; }
        public decimal TotalUpcomingPayments { get; set; }
        public List<OwnerBranchDto> Branches { get; set; } = new();
        public List<string> ChartLabels { get; set; } = new();
        public List<OwnerBranchChartDto> BranchChartData { get; set; } = new();
    }

    public class OwnerBranchDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public int ActiveRepairsCount { get; set; }
        public int LowStockCount { get; set; }
        public decimal DailyRevenue { get; set; }
        public decimal UpcomingPaymentsTotal { get; set; }
        public bool ManagerCanViewProfit { get; set; }
    }

    public class OwnerBranchChartDto
    {
        public string CompanyName { get; set; } = "";
        public List<decimal> DailyRevenues { get; set; } = new();
    }

    public class OwnerRevenueExpenseReportDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<OwnerBranchRevenueExpenseDto> Branches { get; set; } = new();
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal TotalNetProfit { get; set; }
        public decimal TotalProfitMargin { get; set; }
    }

    public class OwnerBranchRevenueExpenseDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public decimal Revenue { get; set; }
        public decimal Expense { get; set; }
        public decimal NetProfit { get; set; }
        public decimal ProfitMargin { get; set; }
    }

    public class OwnerBranchComparisonReportDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = "";
        public List<OwnerBranchComparisonDto> Branches { get; set; } = new();
        public int? BestBranchTenantId { get; set; }

        /// <summary>All owner branches (for the filter dropdown).</summary>
        public List<OwnerBranchOptionDto> AllBranches { get; set; } = new();
        /// <summary>Currently selected tenant IDs (empty = all).</summary>
        public List<int> SelectedTenantIds { get; set; } = new();
    }

    public class OwnerBranchOptionDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
    }

    public class OwnerBranchComparisonDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public int ActiveRepairs { get; set; }
        public int CompletedRepairs { get; set; }
        public decimal TotalSalesRevenue { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal NetProfit { get; set; }
        public int LowStockCount { get; set; }

        // Granular revenue breakdown
        public decimal DeviceRevenue { get; set; }
        public int DeviceSalesCount { get; set; }
        public decimal DeviceProfit { get; set; }

        public decimal AccessoryRevenue { get; set; }
        public int AccessorySalesCount { get; set; }
        public decimal AccessoryProfit { get; set; }

        public decimal RepairRevenue { get; set; }
        public int RepairCount { get; set; }
        public decimal RepairProfit { get; set; }

        // Expense breakdown
        public decimal TotalExpenses { get; set; }
        public decimal TotalSMM { get; set; }
        public int StaffCount { get; set; }

        // Trend (previous month values for % change calculation)
        public decimal PrevMonthRevenue { get; set; }
        public decimal PrevMonthNetProfit { get; set; }
        public int PrevMonthCompletedRepairs { get; set; }

        // Repair performance
        public decimal AverageRepairDays { get; set; }
        public decimal RepairCancellationRate { get; set; }

        // Customer metrics
        public decimal AverageRevenuePerCustomer { get; set; }

        // Staff metrics
        public decimal RevenuePerStaff { get; set; }
        public string? TopSellingStaffName { get; set; }

        // Stock metrics
        public decimal CriticalStockRate { get; set; }
        public decimal StockTurnoverRate { get; set; }
    }

    public class OwnerTargetDistributionDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = "";
        public bool IsLocked { get; set; }
        public int TodayDay { get; set; }
        public List<OwnerBranchTargetRowDto> BranchRows { get; set; } = new();
    }

    public class OwnerBranchTargetRowDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public decimal RevenueTarget { get; set; }
        public decimal ProfitTarget { get; set; }
        public int DeviceSalesTarget { get; set; }
        public int AccessorySalesTarget { get; set; }
        public bool HasTarget { get; set; }
    }

    public class OwnerSaveBranchTargetRequest
    {
        public int TenantId { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public decimal RevenueTarget { get; set; }
        public decimal ProfitTarget { get; set; }
        public int DeviceSalesTarget { get; set; }
        public int AccessorySalesTarget { get; set; }
    }

    public class OwnerBranchSettingsDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public bool ManagerCanViewProfit { get; set; }
    }
}

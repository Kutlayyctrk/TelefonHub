using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class DailyCloseDetailViewModel
    {
        public DateTime Date { get; set; }

        // Revenue breakdown by category
        public decimal RepairRevenue { get; set; }
        public decimal AccessoryRevenue { get; set; }
        public decimal DeviceRevenue { get; set; }

        // Cost breakdown
        public decimal RepairPartCost { get; set; }
        public decimal DeviceCost { get; set; }
        public decimal AccessoryCost { get; set; }

        // Expenses
        public decimal TotalExpenses { get; set; }
        public decimal PurchaseExpense { get; set; }
        public List<DailyCloseExpenseItem> Expenses { get; set; } = [];

        // Completed repairs
        public List<DailyCloseRepairItem> CompletedRepairs { get; set; } = [];

        // Computed totals
        public decimal TotalRevenue => RepairRevenue + AccessoryRevenue + DeviceRevenue;
        public decimal TotalCost => RepairPartCost + DeviceCost + AccessoryCost;
        public decimal GrossProfit => TotalRevenue - TotalCost;
        public decimal NetProfit => GrossProfit - TotalExpenses - PurchaseExpense;

        public bool HasData => CompletedRepairs.Count > 0 || Expenses.Count > 0 ||
                               AccessoryRevenue > 0 || DeviceRevenue > 0;
    }
}

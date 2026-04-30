namespace TT.Application.DTOs.DailyClose
{
    public class DailyCloseDetailResult
    {
        public DateTime Date { get; set; }
        public decimal RepairRevenue { get; set; }
        public decimal AccessoryRevenue { get; set; }
        public decimal DeviceRevenue { get; set; }
        public decimal RepairPartCost { get; set; }
        public decimal DeviceCost { get; set; }
        public decimal AccessoryCost { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal PurchaseExpense { get; set; }
        public List<DailyCloseExpenseDto> Expenses { get; set; } = [];
        public List<DailyCloseRepairDto> CompletedRepairs { get; set; } = [];
    }
}

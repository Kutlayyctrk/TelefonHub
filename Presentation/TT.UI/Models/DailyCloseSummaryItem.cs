namespace TT.UI.Models
{
    public class DailyCloseSummaryItem
    {
        public DateTime Date { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal PurchaseExpense { get; set; }
        public decimal NetProfit => TotalRevenue - TotalExpense - PurchaseExpense;
        public int CompletedRepairsCount { get; set; }
    }
}

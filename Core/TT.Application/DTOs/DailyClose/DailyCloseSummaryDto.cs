namespace TT.Application.DTOs.DailyClose
{
    public class DailyCloseSummaryDto
    {
        public DateTime Date { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpense { get; set; }
        public decimal PurchaseExpense { get; set; }
        public int CompletedRepairsCount { get; set; }
    }
}

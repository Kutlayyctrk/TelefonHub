namespace TT.UI.Models
{
    public class DailyCloseExpenseItem
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Description { get; set; }
    }
}

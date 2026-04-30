namespace TT.Application.DTOs.DailyClose
{
    public class DailyCloseExpenseDto
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Description { get; set; }
    }
}

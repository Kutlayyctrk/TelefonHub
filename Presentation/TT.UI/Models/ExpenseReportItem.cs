using TT.Domain.Enums;
using TT.UI.Helpers;

namespace TT.UI.Models
{
    public class ExpenseReportItem
    {
        public int Id { get; set; }
        public ExpenseCategory ExpenseCategory { get; set; }
        public string? CustomCategoryName { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime ExpenseDate { get; set; }
        public ExpensePeriod Period { get; set; }
        public bool IsRecurring { get; set; }

        public string CategoryDisplayName =>
            ExpenseCategory == ExpenseCategory.Other && !string.IsNullOrEmpty(CustomCategoryName)
                ? CustomCategoryName
                : ExpenseCategory.ToDisplayString();

        public string PeriodDisplayName => Period.ToDisplayString();
    }
}

using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Expense
{
    public class ExpenseReadDto : BaseDto
    {
        public int Id { get; set; }
        public ExpenseCategory ExpenseCategory { get; set; }
        public string? CustomCategoryName { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime ExpenseDate { get; set; }
        public ExpensePeriod Period { get; set; }
        public bool IsRecurring { get; set; }
        public int? ParentExpenseId { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}

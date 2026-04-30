using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class Expense : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public ExpenseCategory ExpenseCategory { get; set; }
        public string? CustomCategoryName { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime ExpenseDate { get; set; }
        public ExpensePeriod Period { get; set; }
        public bool IsRecurring { get; set; }
        public int? ParentExpenseId { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual Expense? ParentExpense { get; set; }
        public virtual ICollection<Expense> ChildExpenses { get; set; } = new List<Expense>();
    }
}

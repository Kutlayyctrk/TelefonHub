using TT.Application.DTOs.Expense;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IExpenseManager : IManager<Expense, ExpenseCreateDto, ExpenseUpdateDto, ExpenseDeleteDto, ExpenseReadDto>
    {
        Task<IEnumerable<ExpenseReadDto>> GetByDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc);
    }
}

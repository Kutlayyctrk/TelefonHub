using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class ExpenseRepository : BaseRepository<Expense>, IExpenseRepository
    {
        public ExpenseRepository(AppDbContext context) : base(context)
        {
        }
    }
}

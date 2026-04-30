using AutoMapper;
using TT.Application.DTOs.Expense;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class ExpenseManager : BaseManager<Expense, ExpenseCreateDto, ExpenseUpdateDto, ExpenseDeleteDto, ExpenseReadDto>, IExpenseManager
    {
        public ExpenseManager(IExpenseRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public async Task<IEnumerable<ExpenseReadDto>> GetByDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<Expense> expenses = await _repository.GetAllAsync(e =>
                e.ExpenseDate >= startDateUtc && e.ExpenseDate < endDateUtc);
            return _mapper.Map<IEnumerable<ExpenseReadDto>>(expenses);
        }
    }
}

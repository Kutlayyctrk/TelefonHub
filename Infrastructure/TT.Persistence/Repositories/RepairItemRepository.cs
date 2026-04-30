using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class RepairItemRepository : BaseRepository<RepairItem>, IRepairItemRepository
    {
        public RepairItemRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<RepairItem> QueryWithIncludes()
        {
            return _dbSet.Include(ri => ri.Part);
        }

        public override async Task<RepairItem?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id && x.Status != DataStatus.Passive);
        }

        public override async Task<IEnumerable<RepairItem>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public override async Task<IEnumerable<RepairItem>> GetAllAsync(Expression<Func<RepairItem, bool>> predicate)
        {
            return await QueryWithIncludes()
                .Where(predicate)
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public async Task<List<RepairItem>> GetByRepairIdsAsync(List<int> repairIds)
        {
            return await QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive)
                .Where(x => repairIds.Contains(x.RepairId))
                .ToListAsync();
        }
    }
}

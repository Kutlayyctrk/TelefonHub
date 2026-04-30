using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class PartRepository : BaseRepository<Part>, IPartRepository
    {
        public PartRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<Part> QueryWithIncludes()
        {
            return _dbSet.Include(p => p.Category);
        }

        public override async Task<Part?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id && x.Status != DataStatus.Passive);
        }

        public override async Task<IEnumerable<Part>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public override async Task<IPagedResult<Part>> GetPagedAsync(int page, int pageSize, Expression<Func<Part, bool>>? filter = null)
        {
            IQueryable<Part> query = QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive);

            if (filter != null)
                query = query.Where(filter);

            int totalCount = await query.CountAsync();

            List<Part> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Part>(items, totalCount, page, pageSize);
        }

        public async Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync()
        {
            var stats = await _dbSet
                .Where(x => x.Status != DataStatus.Passive && x.StockQuantity > 0)
                .GroupBy(x => 1)
                .Select(g => new
                {
                    Count = g.Sum(x => x.StockQuantity),
                    Cost = g.Sum(x => x.PurchasePrice * x.StockQuantity),
                    Value = g.Sum(x => x.SalePrice * x.StockQuantity)
                })
                .FirstOrDefaultAsync();

            return stats != null 
                ? (stats.Count, stats.Cost, stats.Value) 
                : (0, 0m, 0m);
        }
    }
}

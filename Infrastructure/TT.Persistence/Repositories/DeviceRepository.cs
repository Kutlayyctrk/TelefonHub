using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class DeviceRepository : BaseRepository<Device>, IDeviceRepository
    {
        public DeviceRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<Device> QueryWithIncludes()
        {
            return _dbSet
                .Include(d => d.Brand)
                .Include(d => d.Model);
        }

        public override async Task<Device?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public override async Task<IEnumerable<Device>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .ToListAsync();
        }

        public async Task<IEnumerable<Device>> GetFilteredAsync(Expression<Func<Device, bool>> predicate)
        {
            return await QueryWithIncludes()
                .Where(predicate)
                .ToListAsync();
        }

        public async Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync(bool isSecondHand)
        {
            var stats = await _dbSet
                .Where(x => !x.IsSold && x.IsSecondHand == isSecondHand)
                .GroupBy(x => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    Cost = g.Sum(x => x.PurchasePrice),
                    Value = g.Sum(x => x.SalePrice)
                })
                .FirstOrDefaultAsync();

            return stats != null
                ? (stats.Count, stats.Cost, stats.Value)
                : (0, 0m, 0m);
        }

        public async Task<Device?> GetByIdIncludePassiveAsync(int id)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .Include(d => d.Brand)
                .Include(d => d.Model)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
    }
}

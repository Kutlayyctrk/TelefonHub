using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class AccessoryRepository : BaseRepository<Accessory>, IAccessoryRepository
    {
        public AccessoryRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<Accessory> QueryWithIncludes()
        {
            return _dbSet.Include(a => a.Category);
        }

        public override async Task<Accessory?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id && x.Status != DataStatus.Passive);
        }

        public override async Task<IEnumerable<Accessory>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public override async Task<IEnumerable<Accessory>> GetAllAsync(Expression<Func<Accessory, bool>> predicate)
        {
            return await QueryWithIncludes()
                .Where(predicate)
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public override async Task<IPagedResult<Accessory>> GetPagedAsync(int page, int pageSize, Expression<Func<Accessory, bool>>? filter = null)
        {
            IQueryable<Accessory> query = QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive);

            if (filter != null)
                query = query.Where(filter);

            int totalCount = await query.CountAsync();

            List<Accessory> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Accessory>(items, totalCount, page, pageSize);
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

        public async Task<(int TotalAccessoryCount, int LowStockCount, decimal TotalValue)> GetSummaryStatsAsync()
        {
            var query = _dbSet.Where(x => x.Status != DataStatus.Passive);

            int totalCount = await query.CountAsync();
            int lowStockCount = await query.CountAsync(a =>
                a.MinStockLevel >= 0 && ((a.MinStockLevel > 0 && a.StockQuantity > 0 && a.StockQuantity <= a.MinStockLevel) || a.StockQuantity == 0));
            decimal totalValue = await query.SumAsync(a => a.SalePrice * a.StockQuantity);

            return (totalCount, lowStockCount, totalValue);
        }

        public async Task<IPagedResult<Accessory>> SearchPagedAsync(int page, int pageSize, string? search = null, int? categoryId = null, string? stockFilter = null)
        {
            IQueryable<Accessory> query = QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string q = search.Trim().ToLower();
                query = query.Where(a => a.Name.ToLower().Contains(q));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(a => a.CategoryId == categoryId.Value);

            if (!string.IsNullOrEmpty(stockFilter))
            {
                query = stockFilter switch
                {
                    "ok" => query.Where(a => a.MinStockLevel < 0 || (a.StockQuantity > 0 && (a.MinStockLevel == 0 || a.StockQuantity > a.MinStockLevel))),
                    "low" => query.Where(a => a.MinStockLevel > 0 && a.StockQuantity > 0 && a.StockQuantity <= a.MinStockLevel),
                    "out" => query.Where(a => a.MinStockLevel >= 0 && a.StockQuantity == 0),
                    _ => query
                };
            }

            int totalCount = await query.CountAsync();

            List<Accessory> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Accessory>(items, totalCount, page, pageSize);
        }
    }
}

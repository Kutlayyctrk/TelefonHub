using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IAccessoryRepository : IRepository<Accessory>
    {
        Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync();
        Task<(int TotalAccessoryCount, int LowStockCount, decimal TotalValue)> GetSummaryStatsAsync();
        Task<IPagedResult<Accessory>> SearchPagedAsync(int page, int pageSize, string? search = null, int? categoryId = null, string? stockFilter = null);
    }
}

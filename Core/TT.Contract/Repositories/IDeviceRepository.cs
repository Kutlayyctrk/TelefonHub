using System.Linq.Expressions;
using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IDeviceRepository : IRepository<Device>
    {
        Task<IEnumerable<Device>> GetFilteredAsync(Expression<Func<Device, bool>> predicate);
        Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync(bool isSecondHand);
        Task<Device?> GetByIdIncludePassiveAsync(int id);
    }
}

using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class MarketListingRepository : BaseRepository<MarketListing>, IMarketListingRepository
    {
        public MarketListingRepository(AppDbContext context) : base(context)
        {
        }

        public IQueryable<MarketListing> GetAllActiveListingsQuery()
        {
            return _dbSet
                .IgnoreQueryFilters()
                .Where(x => x.IsActive && x.Status != DataStatus.Passive)
                .Include(x => x.Tenant);
        }

        public async Task<MarketListing?> GetListingDetailAsync(int listingId)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .Include(x => x.Tenant)
                .FirstOrDefaultAsync(x => x.Id == listingId && x.IsActive && x.Status != DataStatus.Passive);
        }

        public async Task<MarketListing?> GetActiveListingByDeviceIdAsync(int deviceId)
        {
            return await _dbSet
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.DeviceId == deviceId && x.IsActive && !x.IsSold && x.Status != DataStatus.Passive);
        }
    }
}

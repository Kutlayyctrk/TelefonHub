using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IMarketListingRepository : IRepository<MarketListing>
    {
        /// <summary>
        /// Cross-tenant sorgu — tüm aktif ilanlarý getirir (IgnoreQueryFilters).
        /// Satýldý olarak iþaretlenenler dahil.
        /// </summary>
        IQueryable<MarketListing> GetAllActiveListingsQuery();

        /// <summary>
        /// Cross-tenant — tek ilan detay (IgnoreQueryFilters).
        /// Satýldý olarak iþaretlenenler dahil.
        /// </summary>
        Task<MarketListing?> GetListingDetailAsync(int listingId);

        /// <summary>
        /// Belirli bir DeviceId'ye ait aktif market ilanýný getirir (tenant-scoped deðil).
        /// </summary>
        Task<MarketListing?> GetActiveListingByDeviceIdAsync(int deviceId);
    }
}

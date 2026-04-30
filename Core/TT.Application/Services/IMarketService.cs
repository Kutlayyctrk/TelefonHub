using TT.Application.DTOs.Market;

namespace TT.Application.Services
{
    public interface IMarketService
    {
        // Market'e ilan ekleme/kaldýrma (tenant-scoped)
        Task<int> AddToMarketAsync(MarketListingCreateDto dto, int userId);
        Task RemoveFromMarketAsync(int listingId);
        Task<List<MyMarketListingDto>> GetMyListingsAsync();
        Task<bool> IsDeviceOnMarketAsync(int deviceId);
        Task<Dictionary<int, int>> GetActiveListingMapAsync();

        // Satýþ entegrasyonu
        Task MarkListingAsSoldByDeviceIdAsync(int deviceId);
        Task ReactivateListingByDeviceIdAsync(int deviceId);
        Task CleanupSoldListingsAsync();
        Task<List<int>> GetSoldMarketDeviceIdsAsync(IEnumerable<int> deviceIds);

        // Market arama (cross-tenant)
        Task<MarketSearchResultDto> SearchAsync(MarketSearchFilterDto filter);
        Task<MarketListingDetailDto?> GetListingDetailAsync(int listingId);
        Task IncrementViewCountAsync(int listingId, int currentTenantId);

        // Filtre yardýmcýlarý (cross-tenant)
        Task<List<string>> GetAvailableCitiesAsync();
        Task<List<string>> GetDistrictsAsync(string city);
        Task<List<string>> GetAvailableBrandsAsync();
        Task<List<string>> GetAvailableModelsAsync(string? brandName);
        Task<List<string>> GetAvailableStoragesAsync();
        Task<List<string>> GetAvailableColorsAsync();

        // Tenant konum yönetimi
        Task<bool> HasTenantLocationAsync();
        Task UpdateTenantLocationAsync(TenantLocationUpdateDto dto);
        Task<TenantLocationUpdateDto?> GetTenantLocationAsync();
    }
}

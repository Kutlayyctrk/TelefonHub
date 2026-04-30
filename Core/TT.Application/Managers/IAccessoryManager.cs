using TT.Application.DTOs.Accessory;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IAccessoryManager : IManager<Accessory, AccessoryCreateDto, AccessoryUpdateDto, AccessoryDeleteDto, AccessoryReadDto>
    {
        Task<AccessoryReadDto> SellAsync(AccessorySellDto dto);
        Task<AccessoryReadDto> UndoSaleAsync(int accessoryId, int quantity, decimal unitSalePrice);
        Task<IEnumerable<AccessoryReadDto>> GetSoldInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc);
        Task<List<string>> GetAllNamesAsync();
        Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync();
        Task<(int TotalAccessoryCount, int LowStockCount, decimal TotalValue)> GetSummaryStatsAsync();
        Task<IPagedResult<AccessoryReadDto>> SearchPagedAsync(int page, int pageSize, string? search = null, int? categoryId = null, string? stockFilter = null);
        Task<List<AccessoryReadDto>> GetLowStockAsync();
    }
}

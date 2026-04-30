using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairModels;

namespace TT.Application.Services
{
    public interface IRepairService
    {
        Task<RepairIndexModel> GetIndexModelAsync(int page, int pageSize, string? filter = null, string? status = null, string? searchQuery = null);
        Task<RepairReadDto?> GetByIdAsync(int id);
        Task<RepairReadDto> CreateAsync(RepairCreateDto dto);
        Task<RepairReadDto> UpdateAsync(RepairUpdateDto dto);
        Task DeleteAsync(int id);
        Task<IEnumerable<RepairDeadlineDto>> GetActiveDeadlinesAsync();
        Task<RepairDropdownModel> GetDropdownsAsync();
        Task<RepairPartDropdownModel> GetPartDropdownsAsync(int repairId);
        Task AddRepairItemAsync(int repairId, int partId, int quantity, RepairUpdateDto repairDto);
        Task RemoveRepairItemAsync(int repairItemId, int repairId, RepairUpdateDto repairDto);
        Task SaveRepairFormAsync(RepairUpdateDto dto);
        Task CancelRepairAsync(int repairId, string cancellationReason);
        Task<int> CreateQuickPartAsync(int categoryId, string name, int stockQuantity, decimal purchasePrice, decimal salePrice, int? supplierId = null);
        Task<List<RepairHistoryItemDto>> GetCompletedRepairsAsync(DateTime startDate, DateTime endDate);
        Task<DeviceBrandReadDto> CreateQuickBrandAsync(string name);
        Task<DeviceModelReadDto> CreateQuickModelAsync(int brandId, string name);
        Task<int> QuickPurchasePartAsync(int partId, int quantity, decimal purchasePrice, int? supplierId = null);
    }
}

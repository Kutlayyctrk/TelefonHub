using TT.Application.DTOs.Part;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IPartManager : IManager<Part, PartCreateDto, PartUpdateDto, PartDeleteDto, PartReadDto>
    {
        Task<IEnumerable<PartReadDto>> GetByIdsAsync(List<int> partIds);
        Task<List<string>> GetAllNamesAsync();
        Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync();
        Task<List<PartReadDto>> GetLowStockAsync();
    }
}

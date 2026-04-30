using AutoMapper;
using TT.Application.DTOs.Part;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class PartManager : BaseManager<Part, PartCreateDto, PartUpdateDto, PartDeleteDto, PartReadDto>, IPartManager
    {
        public PartManager(IPartRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public async Task<IEnumerable<PartReadDto>> GetByIdsAsync(List<int> partIds)
        {
            IEnumerable<Part> parts = await _repository.GetAllAsync(p => partIds.Contains(p.Id));
            return _mapper.Map<IEnumerable<PartReadDto>>(parts);
        }

        public async Task<List<string>> GetAllNamesAsync()
        {
            IEnumerable<Part> parts = await _repository.GetAllAsync();
            return parts.Select(p => p.Name).ToList();
        }

        public async Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync()
        {
            return await ((IPartRepository)_repository).GetInventoryValueStatsAsync();
        }

        public async Task<List<PartReadDto>> GetLowStockAsync()
        {
            IEnumerable<Part> parts = await _repository.GetAllAsync(p =>
                p.MinStockLevel >= 0 && (p.StockQuantity == 0 || (p.MinStockLevel > 0 && p.StockQuantity <= p.MinStockLevel)));
            return _mapper.Map<List<PartReadDto>>(parts);
        }
    }
}

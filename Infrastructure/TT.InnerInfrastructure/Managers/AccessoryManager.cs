using TT.Domain.Utilities;
using AutoMapper;
using TT.Application.DTOs.Accessory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class AccessoryManager : BaseManager<Accessory, AccessoryCreateDto, AccessoryUpdateDto, AccessoryDeleteDto, AccessoryReadDto>, IAccessoryManager
    {
        public AccessoryManager(IAccessoryRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public async Task<AccessoryReadDto> SellAsync(AccessorySellDto dto)
        {
            Accessory entity = await _repository.GetByIdAsync(dto.AccessoryId)
                ?? throw new KeyNotFoundException($"Aksesuar bulunamadý. Id: {dto.AccessoryId}");

            if (dto.Quantity > entity.StockQuantity)
                throw new InvalidOperationException($"Yetersiz stok. Mevcut: {entity.StockQuantity}, Talep: {dto.Quantity}");

            decimal effectivePrice = dto.SalePrice ?? entity.SalePrice;
            entity.StockQuantity -= dto.Quantity;
            entity.TotalSoldQuantity += dto.Quantity;
            entity.TotalSoldRevenue += effectivePrice * dto.Quantity;
            entity.LastSoldDate = TTDateTime.Now;
            _repository.Update(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<AccessoryReadDto>(entity);
        }

        public async Task<AccessoryReadDto> UndoSaleAsync(int accessoryId, int quantity, decimal unitSalePrice)
        {
            Accessory entity = await _repository.GetByIdAsync(accessoryId)
                ?? throw new KeyNotFoundException($"Aksesuar bulunamadý. Id: {accessoryId}");

            if (quantity <= 0)
                throw new InvalidOperationException("\u0130ptal miktar\u0131 en az 1 olmal\u0131d\u0131r.");

            if (quantity > entity.TotalSoldQuantity)
                throw new InvalidOperationException($"\u0130ptal miktar\u0131 toplam sat\u0131\u015f adedini a\u015famaz. Toplam sat\u0131lan: {entity.TotalSoldQuantity}");

            decimal revenueToRemove = unitSalePrice * quantity;
            if (revenueToRemove > entity.TotalSoldRevenue)
                revenueToRemove = entity.TotalSoldRevenue;

            entity.StockQuantity += quantity;
            entity.TotalSoldQuantity -= quantity;
            entity.TotalSoldRevenue -= revenueToRemove;
            if (entity.TotalSoldRevenue < 0) entity.TotalSoldRevenue = 0;

            _repository.Update(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<AccessoryReadDto>(entity);
        }

        public async Task<IEnumerable<AccessoryReadDto>> GetSoldInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<Accessory> accessories = await _repository.GetAllAsync(a =>
                a.TotalSoldQuantity > 0 &&
                (
                    (a.LastSoldDate.HasValue && a.LastSoldDate.Value >= startDateUtc && a.LastSoldDate.Value < endDateUtc) ||
                    (!a.LastSoldDate.HasValue && a.CreatedDate >= startDateUtc && a.CreatedDate < endDateUtc)
                ));
            return _mapper.Map<IEnumerable<AccessoryReadDto>>(accessories);
        }

        public async Task<List<string>> GetAllNamesAsync()
        {
            IEnumerable<Accessory> accessories = await _repository.GetAllAsync();
            return accessories.Select(a => a.Name).ToList();
        }

        public async Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync()
        {
            return await ((IAccessoryRepository)_repository).GetInventoryValueStatsAsync();
        }

        public async Task<(int TotalAccessoryCount, int LowStockCount, decimal TotalValue)> GetSummaryStatsAsync()
        {
            return await ((IAccessoryRepository)_repository).GetSummaryStatsAsync();
        }

        public async Task<IPagedResult<AccessoryReadDto>> SearchPagedAsync(int page, int pageSize, string? search = null, int? categoryId = null, string? stockFilter = null)
        {
            IPagedResult<Accessory> pagedEntities = await ((IAccessoryRepository)_repository).SearchPagedAsync(page, pageSize, search, categoryId, stockFilter);
            IReadOnlyList<AccessoryReadDto> mappedItems = _mapper.Map<IReadOnlyList<AccessoryReadDto>>(pagedEntities.Items);
            return new PagedResult<AccessoryReadDto>(mappedItems, pagedEntities.TotalCount, pagedEntities.Page, pagedEntities.PageSize);
        }

        public async Task<List<AccessoryReadDto>> GetLowStockAsync()
        {
            IEnumerable<Accessory> accessories = await _repository.GetAllAsync(a =>
                a.MinStockLevel >= 0 && (a.StockQuantity == 0 || (a.MinStockLevel > 0 && a.StockQuantity <= a.MinStockLevel)));
            return _mapper.Map<List<AccessoryReadDto>>(accessories);
        }
    }
}

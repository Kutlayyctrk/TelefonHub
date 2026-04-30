using TT.Domain.Utilities;
using AutoMapper;
using TT.Application.DTOs.RepairItem;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class RepairItemManager : BaseManager<RepairItem, RepairItemCreateDto, RepairItemUpdateDto, RepairItemDeleteDto, RepairItemReadDto>, IRepairItemManager
    {
        private readonly IPartRepository _partRepository;
        private readonly IRepairRepository _repairRepository;
        private readonly IRepairItemRepository _repairItemRepository;

        /// <summary>
        /// Bu ayki (UTC) aktif tamirlerde kullan�lan toplam yedek par�a adedini d�ner.
        /// </summary>
        public async Task<int> GetCurrentMonthUsedPartCountAsync()
        {
            var now = TTDateTime.Now;
            var firstDayOfMonth = new DateTime(now.Year, now.Month, 1);

            // Sadece bu ay olu�turulan ve pasif olmayan tamirler
            var repairsThisMonth = await _repairRepository.GetAllAsync(r =>
                r.CreatedDate >= firstDayOfMonth && r.Status != TT.Domain.Enums.DataStatus.Passive);
            var repairIds = repairsThisMonth.Select(r => r.Id).ToList();
            if (!repairIds.Any())
                return 0;

            var items = await _repairItemRepository.GetAllAsync(ri => repairIds.Contains(ri.RepairId) && ri.Status != TT.Domain.Enums.DataStatus.Passive);
            return items.Sum(i => i.Quantity);
        }

        public RepairItemManager(
            IRepairItemRepository repository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ITenantResolver tenantResolver,
            IPartRepository partRepository,
            IRepairRepository repairRepository)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
            _partRepository = partRepository;
            _repairRepository = repairRepository;
            _repairItemRepository = repository;
        }

        public async Task<List<RepairItemReadDto>> GetByRepairIdsAsync(List<int> repairIds)
        {
            List<RepairItem> items = await _repairItemRepository.GetByRepairIdsAsync(repairIds);
            return _mapper.Map<List<RepairItemReadDto>>(items);
        }

        public override async Task<RepairItemReadDto?> GetByIdAsync(int id)
        {
            RepairItem? entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;

            Repair? repair = await _repairRepository.GetByIdAsync(entity.RepairId);
            if (repair == null)
                return null;

            return _mapper.Map<RepairItemReadDto>(entity);
        }

        public override async Task<IEnumerable<RepairItemReadDto>> GetAllAsync()
        {
            IEnumerable<Repair> tenantRepairs = await _repairRepository.GetAllAsync();
            HashSet<int> tenantRepairIds = tenantRepairs.Select(r => r.Id).ToHashSet();

            IEnumerable<RepairItem> allItems = await _repository.GetAllAsync();
            IEnumerable<RepairItem> tenantItems = allItems.Where(ri => tenantRepairIds.Contains(ri.RepairId));

            return _mapper.Map<IEnumerable<RepairItemReadDto>>(tenantItems);
        }

        public override async Task<RepairItemReadDto> UpdateAsync(RepairItemUpdateDto dto)
        {
            int id = dto.Id;
            RepairItem entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"RepairItem bulunamadi. Id: {id}");

            Repair repair = await _repairRepository.GetByIdAsync(entity.RepairId)
                ?? throw new KeyNotFoundException($"Repair bulunamadi. Id: {entity.RepairId}");

            int oldQuantity = entity.Quantity;
            int newQuantity = dto.Quantity;
            int qtyDiff = newQuantity - oldQuantity;

            // Stok farkını ayarla
            if (qtyDiff != 0)
            {
                Part? part = await _partRepository.GetByIdAsync(entity.PartId);
                if (part != null)
                {
                    if (qtyDiff > 0 && part.StockQuantity < qtyDiff)
                        throw new InvalidOperationException($"Yetersiz stok. Mevcut: {part.StockQuantity}, Ek talep: {qtyDiff}");

                    part.StockQuantity -= qtyDiff; // pozitif fark -> stok düşer, negatif fark -> stok artar
                    _partRepository.Update(part);
                }
            }

            _mapper.Map(dto, entity);
            _repository.Update(entity);
            await _unitOfWork.CommitAsync();

            await RecalculateRepairTotalsAsync(entity.RepairId);

            return _mapper.Map<RepairItemReadDto>(entity);
        }

        public override async Task<RepairItemReadDto> CreateAsync(RepairItemCreateDto dto)
        {
            Repair repair = await _repairRepository.GetByIdAsync(dto.RepairId)
                ?? throw new KeyNotFoundException($"Tamir kaydı bulunamadı. Id: {dto.RepairId}");

            Part part = await _partRepository.GetByIdAsync(dto.PartId)
                ?? throw new KeyNotFoundException($"Parça bulunamadı. Id: {dto.PartId}");

            if (dto.Quantity > part.StockQuantity)
                throw new InvalidOperationException($"Yetersiz stok. Mevcut: {part.StockQuantity}, Talep: {dto.Quantity}");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                RepairItem entity = _mapper.Map<RepairItem>(dto);
                entity.UnitPurchasePrice = part.PurchasePrice;

                part.StockQuantity -= dto.Quantity;
                _partRepository.Update(part);

                await _repository.AddAsync(entity);
                await _unitOfWork.CommitAsync();

                await RecalculateRepairTotalsAsync(dto.RepairId);

                await _unitOfWork.CommitTransactionAsync();

                return _mapper.Map<RepairItemReadDto>(entity);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public override async Task DeleteAsync(RepairItemDeleteDto dto)
        {
            int id = dto.Id;
            RepairItem entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"RepairItem bulunamadi. Id: {id}");

            Repair repair = await _repairRepository.GetByIdAsync(entity.RepairId)
                ?? throw new KeyNotFoundException($"Repair bulunamadi. Id: {entity.RepairId}");

            int repairId = entity.RepairId;

            Part part = await _partRepository.GetByIdAsync(entity.PartId);
            if (part != null)
            {
                part.StockQuantity += entity.Quantity;
                _partRepository.Update(part);
            }

            _repository.Delete(entity);
            await _unitOfWork.CommitAsync();

            await RecalculateRepairTotalsAsync(repairId);
        }

        private async Task RecalculateRepairTotalsAsync(int repairId)
        {
            Repair repair = await _repairRepository.GetByIdAsync(repairId);
            if (repair == null) return;

            IEnumerable<RepairItem> allItems = await _repairItemRepository.GetAllAsync(ri => ri.RepairId == repairId);
            decimal partsCost = allItems.Sum(ri => ri.Quantity * ri.UnitPurchasePrice);

            // VatAmount ve CommissionAmount'u yeniden hesapla (RepairManager.UpdateAsync ile aynı formül)
            decimal vatPct = repair.VatPercent ?? 0;
            decimal commPct = repair.CommissionPercent ?? 0;
            repair.VatAmount = Math.Round(repair.RepairPrice * vatPct / 100m, 2);
            repair.CommissionAmount = Math.Round(repair.RepairPrice * commPct / 100m, 2);

            repair.TotalCost = partsCost + repair.VatAmount + repair.CommissionAmount;
            repair.TotalProfit = repair.RepairPrice - partsCost - repair.VatAmount - repair.CommissionAmount;

            _repairRepository.Update(repair);
            await _unitOfWork.CommitAsync();
        }
    }
}

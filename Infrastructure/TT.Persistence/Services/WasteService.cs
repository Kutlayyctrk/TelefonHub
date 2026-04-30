using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Waste;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class WasteService : IWasteService
    {
        private readonly IWasteRepository _wasteRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ITenantResolver _tenantResolver;
        private readonly AppDbContext _context;
        private readonly IAutoNotificationService _autoNotification;

        public WasteService(
            IWasteRepository wasteRepository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ITenantResolver tenantResolver,
            AppDbContext context,
            IAutoNotificationService autoNotification)
        {
            _wasteRepository = wasteRepository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _tenantResolver = tenantResolver;
            _context = context;
            _autoNotification = autoNotification;
        }

        public async Task<WasteRecordReadDto> CreateAsync(WasteRecordCreateDto dto, int createdByUserId)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId <= 0)
                throw new InvalidOperationException("TenantId bulunamad\u0131. L\u00fctfen tekrar giri\u015f yap\u0131n\u0131z.");

            (string itemName, decimal unitCost) = await ResolveItemAsync(dto.ItemType, dto.ItemId);

            WasteRecord record = new WasteRecord
            {
                TenantId = tenantId,
                ItemType = dto.ItemType,
                ItemId = dto.ItemId,
                ItemName = itemName,
                Quantity = dto.Quantity,
                UnitCost = unitCost,
                TotalCost = unitCost * dto.Quantity,
                Reason = dto.Reason,
                WasteStatus = WasteStatus.PendingApproval,
                CreatedByUserId = createdByUserId,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            await _wasteRepository.AddAsync(record);
            await _unitOfWork.CommitAsync();

            // Auto-notification: Yonetici'ye zayi onayi bildirimi
            await _autoNotification.SendToRoleAsync(tenantId, TenantRole.Yonetici,
                "Bekleyen Zayi Onay\u0131",
                $"Yeni zayi kayd\u0131: {itemName} x{dto.Quantity}. Onay\u0131n\u0131z bekleniyor.",
                NotificationType.Warning,
                "/Waste");

            return await LoadReadDtoAsync(record.Id);
        }

        public async Task<WasteRecordReadDto> ApproveAsync(int id, int approvedByUserId)
        {
            WasteRecord record = await _wasteRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Zayi kayd\u0131 bulunamad\u0131. Id: {id}");

            if (record.WasteStatus != WasteStatus.PendingApproval)
                throw new InvalidOperationException("Yaln\u0131zca onay bekleyen kay\u0131tlar onaylanabilir.");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                await DeductStockAsync(record.ItemType, record.ItemId, record.Quantity);

                Expense expense = new Expense
                {
                    TenantId = record.TenantId,
                    ExpenseCategory = ExpenseCategory.Zayi,
                    Amount = record.TotalCost,
                    Description = $"Zayi \u2014 {record.ItemName} x{record.Quantity}" +
                                  (string.IsNullOrEmpty(record.Reason) ? string.Empty : $" ({record.Reason})"),
                    ExpenseDate = TTDateTime.Now,
                    Period = ExpensePeriod.OneTime,
                    IsRecurring = false,
                    CreatedDate = TTDateTime.Now,
                    Status = DataStatus.Inserted
                };
                await _context.Expenses.AddAsync(expense);
                await _context.SaveChangesAsync();

                record.WasteStatus = WasteStatus.Approved;
                record.ApprovedByUserId = approvedByUserId;
                record.ApprovedAt = TTDateTime.Now;
                record.ExpenseId = expense.Id;
                record.UpdatedDate = TTDateTime.Now;
                _wasteRepository.Update(record);
                await _unitOfWork.CommitAsync();

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            // Auto-notification: Kaydi olusturan kullaniciya onay bildirimi
            await _autoNotification.SendToRoleAsync(record.TenantId, TenantRole.Kasiyer,
                "Zayi Kayd\u0131 Onayland\u0131",
                $"Zayi kayd\u0131n\u0131z onayland\u0131: {record.ItemName} x{record.Quantity}",
                NotificationType.Success,
                "/Waste");

            return await LoadReadDtoAsync(record.Id);
        }

        public async Task<WasteRecordReadDto> RejectAsync(int id, int approvedByUserId, string? rejectionNote)
        {
            WasteRecord record = await _wasteRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Zayi kayd\u0131 bulunamad\u0131. Id: {id}");

            if (record.WasteStatus != WasteStatus.PendingApproval)
                throw new InvalidOperationException("Yaln\u0131zca onay bekleyen kay\u0131tlar reddedilebilir.");

            record.WasteStatus = WasteStatus.Rejected;
            record.ApprovedByUserId = approvedByUserId;
            record.ApprovedAt = TTDateTime.Now;
            record.RejectionNote = rejectionNote;
            record.UpdatedDate = TTDateTime.Now;
            _wasteRepository.Update(record);
            await _unitOfWork.CommitAsync();

            // Auto-notification: Kaydi olusturan kullaniciya red bildirimi
            await _autoNotification.SendToRoleAsync(record.TenantId, TenantRole.Kasiyer,
                "Zayi Kayd\u0131 Reddedildi",
                $"Zayi kayd\u0131n\u0131z reddedildi: {record.ItemName}" + (string.IsNullOrEmpty(rejectionNote) ? "" : $" \u2014 {rejectionNote}"),
                NotificationType.Warning,
                "/Waste");

            return await LoadReadDtoAsync(record.Id);
        }

        public async Task<IEnumerable<WasteRecordReadDto>> GetAllAsync()
        {
            IEnumerable<WasteRecord> records = await _context.WasteRecords
                .AsNoTracking()
                .Include(w => w.CreatedByUser)
                .Include(w => w.ApprovedByUser)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<WasteRecordReadDto>>(records);
        }

        public async Task<IEnumerable<WasteRecordReadDto>> GetFilteredAsync(
            WasteStatus? status, DateTime? startDate, DateTime? endDate, string? itemType)
        {
            IQueryable<WasteRecord> query = _context.WasteRecords
                .AsNoTracking()
                .Include(w => w.CreatedByUser)
                .Include(w => w.ApprovedByUser);

            if (status.HasValue)
                query = query.Where(w => w.WasteStatus == status.Value);

            if (startDate.HasValue)
                query = query.Where(w => w.CreatedDate >= startDate.Value.Date);

            if (endDate.HasValue)
                query = query.Where(w => w.CreatedDate < endDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(itemType))
                query = query.Where(w => w.ItemType == itemType);

            List<WasteRecord> records = await query
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();

            return _mapper.Map<IEnumerable<WasteRecordReadDto>>(records);
        }

        public async Task<WasteRecordReadDto?> GetByIdAsync(int id)
        {
            WasteRecord? record = await _context.WasteRecords
                .AsNoTracking()
                .Include(w => w.CreatedByUser)
                .Include(w => w.ApprovedByUser)
                .FirstOrDefaultAsync(w => w.Id == id);

            return record == null ? null : _mapper.Map<WasteRecordReadDto>(record);
        }

        // Yardimcilar

        private async Task<(string Name, decimal UnitCost)> ResolveItemAsync(string itemType, int itemId)
        {
            if (itemType == "Accessory")
            {
                Accessory? acc = await _context.Accessories.FirstOrDefaultAsync(a => a.Id == itemId);
                if (acc == null) throw new KeyNotFoundException($"Aksesuar bulunamad\u0131. Id: {itemId}");
                if (acc.StockQuantity <= 0) throw new InvalidOperationException($"'{acc.Name}' i\u00e7in yeterli stok yok.");
                return (acc.Name, acc.PurchasePrice);
            }
            else if (itemType == "SparePart")
            {
                Part? part = await _context.Parts.FirstOrDefaultAsync(p => p.Id == itemId);
                if (part == null) throw new KeyNotFoundException($"Yedek par\u00e7a bulunamad\u0131. Id: {itemId}");
                if (part.StockQuantity <= 0) throw new InvalidOperationException($"'{part.Name}' i\u00e7in yeterli stok yok.");
                return (part.Name, part.PurchasePrice);
            }
            throw new ArgumentException($"Ge\u00e7ersiz ItemType: {itemType}");
        }

        private async Task DeductStockAsync(string itemType, int itemId, int quantity)
        {
            if (itemType == "Accessory")
            {
                Accessory? acc = await _context.Accessories.FirstOrDefaultAsync(a => a.Id == itemId);
                if (acc == null) throw new KeyNotFoundException($"Aksesuar bulunamad\u0131. Id: {itemId}");
                if (acc.StockQuantity < quantity)
                    throw new InvalidOperationException($"Yetersiz stok. Mevcut: {acc.StockQuantity}, Talep: {quantity}");
                acc.StockQuantity -= quantity;
                acc.UpdatedDate = TTDateTime.Now;
            }
            else if (itemType == "SparePart")
            {
                Part? part = await _context.Parts.FirstOrDefaultAsync(p => p.Id == itemId);
                if (part == null) throw new KeyNotFoundException($"Yedek par\u00e7a bulunamad\u0131. Id: {itemId}");
                if (part.StockQuantity < quantity)
                    throw new InvalidOperationException($"Yetersiz stok. Mevcut: {part.StockQuantity}, Talep: {quantity}");
                part.StockQuantity -= quantity;
                part.UpdatedDate = TTDateTime.Now;
            }
        }

        private async Task<WasteRecordReadDto> LoadReadDtoAsync(int id)
        {
            WasteRecord record = await _context.WasteRecords
                .Include(w => w.CreatedByUser)
                .Include(w => w.ApprovedByUser)
                .FirstAsync(w => w.Id == id);

            return _mapper.Map<WasteRecordReadDto>(record);
        }
    }
}

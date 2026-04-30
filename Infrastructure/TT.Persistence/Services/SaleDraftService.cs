using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TT.Application.DTOs.Sale;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class SaleDraftService : ISaleDraftService
    {
        private readonly AppDbContext _context;

        private static readonly JsonSerializerOptions _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public SaleDraftService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SaleDraftReadDto> CreateAsync(SaleDraftCreateDto dto, int createdByUserId, int tenantId)
        {
            if (string.IsNullOrWhiteSpace(dto.CustomerName))
                throw new ArgumentException("Müþteri adý zorunludur.");

            if (dto.Items == null || dto.Items.Count == 0)
                throw new ArgumentException("Sepette en az bir ürün olmalýdýr.");

            string itemsJson = JsonSerializer.Serialize(dto.Items, _json);
            decimal total = dto.Items.Sum(i => i.SalePrice * i.Quantity);

            SaleDraft draft = new SaleDraft
            {
                TenantId = tenantId,
                CustomerName = dto.CustomerName.Trim(),
                ItemsJson = itemsJson,
                ItemCount = dto.Items.Count,
                EstimatedTotal = total,
                DraftStatus = SaleDraftStatus.Bekliyor,
                CreatedByUserId = createdByUserId,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            await _context.SaleDrafts.AddAsync(draft);
            await _context.SaveChangesAsync();

            return await LoadReadDtoAsync(draft.Id, tenantId);
        }

        public async Task<List<SaleDraftReadDto>> GetPendingAsync(int tenantId)
        {
            List<SaleDraft> drafts = await _context.SaleDrafts
                .AsNoTracking()
                .Include(d => d.CreatedByUser)
                .Where(d => d.DraftStatus == SaleDraftStatus.Bekliyor)
                .OrderByDescending(d => d.CreatedDate)
                .ToListAsync();

            return drafts.Select(d => MapToReadDto(d)).ToList();
        }

        public async Task<SaleDraftReadDto?> GetByIdAsync(int id, int tenantId)
        {
            SaleDraft? draft = await _context.SaleDrafts
                .AsNoTracking()
                .Include(d => d.CreatedByUser)
                .FirstOrDefaultAsync(d => d.Id == id);

            return draft == null ? null : MapToReadDto(draft);
        }

        public async Task CompleteDraftAsync(int id, int completedByUserId, int tenantId)
        {
            SaleDraft draft = await _context.SaleDrafts
                .FirstOrDefaultAsync(d => d.Id == id)
                ?? throw new KeyNotFoundException($"Taslak bulunamadý. Id: {id}");

            if (draft.DraftStatus != SaleDraftStatus.Bekliyor)
                throw new InvalidOperationException("Yalnýzca bekleyen taslaklar tamamlanabilir.");

            draft.DraftStatus = SaleDraftStatus.Tamamlandi;
            draft.CompletedByUserId = completedByUserId;
            draft.CompletedAt = TTDateTime.Now;
            draft.UpdatedDate = TTDateTime.Now;

            await _context.SaveChangesAsync();
        }

        public async Task CancelDraftAsync(int id, int tenantId)
        {
            SaleDraft draft = await _context.SaleDrafts
                .FirstOrDefaultAsync(d => d.Id == id)
                ?? throw new KeyNotFoundException($"Taslak bulunamadý. Id: {id}");

            if (draft.DraftStatus != SaleDraftStatus.Bekliyor)
                throw new InvalidOperationException("Yalnýzca bekleyen taslaklar iptal edilebilir.");

            draft.DraftStatus = SaleDraftStatus.Iptal;
            draft.UpdatedDate = TTDateTime.Now;
            draft.Status = DataStatus.Passive;
            draft.PassiveDate = TTDateTime.Now;

            await _context.SaveChangesAsync();
        }

        public async Task<BarcodeProductDto> LookupBarcodeAsync(string barcodeNumber, int tenantId)
        {
            if (string.IsNullOrWhiteSpace(barcodeNumber))
                return new BarcodeProductDto { Found = false };

            // Search devices (unsold only)
            Device? device = await _context.Devices
                .AsNoTracking()
                .Include(d => d.Brand)
                .Include(d => d.Model)
                .Where(d => d.BarcodeNumber == barcodeNumber && !d.IsSold)
                .FirstOrDefaultAsync();

            if (device != null)
            {
                string modelName = !string.IsNullOrEmpty(device.CustomModelName)
                    ? device.CustomModelName
                    : (device.Model?.Name ?? string.Empty);

                return new BarcodeProductDto
                {
                    Found = true,
                    ItemType = "Device",
                    ItemId = device.Id,
                    ItemName = $"{device.Brand?.Name} {modelName}".Trim(),
                    Category = device.IsSecondHand ? "2. El Cihaz" : "Sýfýr Cihaz",
                    SalePrice = device.SalePrice,
                    StockQuantity = device.IsSold ? 0 : 1,
                    BarcodeNumber = barcodeNumber
                };
            }

            // Search accessories (in stock)
            Accessory? accessory = await _context.Accessories
                .AsNoTracking()
                .Include(a => a.Category)
                .Where(a => a.BarcodeNumber == barcodeNumber && a.StockQuantity > 0)
                .FirstOrDefaultAsync();

            if (accessory != null)
            {
                return new BarcodeProductDto
                {
                    Found = true,
                    ItemType = "Accessory",
                    ItemId = accessory.Id,
                    ItemName = accessory.Name,
                    Category = accessory.Category?.Name,
                    SalePrice = accessory.SalePrice,
                    StockQuantity = accessory.StockQuantity,
                    BarcodeNumber = barcodeNumber
                };
            }

            return new BarcodeProductDto { Found = false };
        }

        // ?? Helpers ??????????????????????????????????????????????????????????

        private async Task<SaleDraftReadDto> LoadReadDtoAsync(int id, int tenantId)
        {
            SaleDraft draft = await _context.SaleDrafts
                .Include(d => d.CreatedByUser)
                .FirstAsync(d => d.Id == id);

            return MapToReadDto(draft);
        }

        private static SaleDraftReadDto MapToReadDto(SaleDraft draft)
        {
            List<SaleDraftItemDto> items = [];
            if (!string.IsNullOrEmpty(draft.ItemsJson))
            {
                try
                {
                    items = JsonSerializer.Deserialize<List<SaleDraftItemDto>>(draft.ItemsJson, _json) ?? [];
                }
                catch
                {
                    items = [];
                }
            }

            return new SaleDraftReadDto
            {
                Id = draft.Id,
                CustomerName = draft.CustomerName,
                ItemCount = draft.ItemCount,
                EstimatedTotal = draft.EstimatedTotal,
                DraftStatus = draft.DraftStatus,
                CreatedByUserName = draft.CreatedByUser?.FullName ?? string.Empty,
                CreatedDate = draft.CreatedDate,
                Items = items
            };
        }
    }
}

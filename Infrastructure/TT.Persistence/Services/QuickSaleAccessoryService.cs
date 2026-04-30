using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class QuickSaleAccessoryService : IQuickSaleAccessoryService
    {
        private readonly AppDbContext _context;

        public QuickSaleAccessoryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<QuickSaleSlotDto>> GetSlotsAsync(int tenantId)
        {
            var existing = await _context.QuickSaleAccessories
                .Where(q => q.TenantId == tenantId && q.Status != DataStatus.Passive)
                .Include(q => q.Accessory)
                .OrderBy(q => q.DisplayOrder)
                .ToListAsync();

            var slots = new List<QuickSaleSlotDto>();
            for (int i = 1; i <= 10; i++)
            {
                var match = existing.FirstOrDefault(e => e.DisplayOrder == i);
                slots.Add(new QuickSaleSlotDto
                {
                    DisplayOrder = i,
                    AccessoryId = match?.AccessoryId,
                    AccessoryName = match?.Accessory?.Name
                });
            }
            return slots;
        }

        public async Task SaveSlotsAsync(int tenantId, List<SaveQuickSaleSlotDto> slots)
        {
            var existing = await _context.QuickSaleAccessories
                .Where(q => q.TenantId == tenantId)
                .ToListAsync();

            foreach (var slot in slots)
            {
                if (slot.DisplayOrder < 1 || slot.DisplayOrder > 10) continue;

                var current = existing.FirstOrDefault(e => e.DisplayOrder == slot.DisplayOrder);

                if (slot.AccessoryId.HasValue && slot.AccessoryId.Value > 0)
                {
                    if (current != null)
                    {
                        current.AccessoryId = slot.AccessoryId.Value;
                        current.Status = DataStatus.Updated;
                        current.UpdatedDate = TTDateTime.Now;
                    }
                    else
                    {
                        _context.QuickSaleAccessories.Add(new QuickSaleAccessory
                        {
                            TenantId = tenantId,
                            AccessoryId = slot.AccessoryId.Value,
                            DisplayOrder = slot.DisplayOrder,
                            CreatedDate = TTDateTime.Now,
                            Status = DataStatus.Inserted
                        });
                    }
                }
                else
                {
                    // Empty slot — remove if exists
                    if (current != null)
                    {
                        _context.QuickSaleAccessories.Remove(current);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<QuickSaleChipDto>> GetChipsForSalesPageAsync(int tenantId)
        {
            return await _context.QuickSaleAccessories
                .Where(q => q.TenantId == tenantId && q.Status != DataStatus.Passive)
                .Include(q => q.Accessory)
                    .ThenInclude(a => a.Category)
                .OrderBy(q => q.DisplayOrder)
                .Select(q => new QuickSaleChipDto
                {
                    AccessoryId = q.AccessoryId,
                    Name = q.Accessory.Name,
                    SalePrice = q.Accessory.SalePrice,
                    StockQuantity = q.Accessory.StockQuantity,
                    CategoryId = q.Accessory.CategoryId,
                    CategoryName = q.Accessory.Category.Name,
                    PurchasePrice = q.Accessory.PurchasePrice,
                    DisplayOrder = q.DisplayOrder
                })
                .ToListAsync();
        }
    }
}

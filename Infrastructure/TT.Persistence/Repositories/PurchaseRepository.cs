using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class PurchaseRepository : BaseRepository<Purchase>, IPurchaseRepository
    {
        public PurchaseRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Purchase?> GetByIdWithSupplierAsync(int id)
        {
            return await _dbSet
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(p => p.Id == id && p.Status != TT.Domain.Enums.DataStatus.Passive);
        }

        public async Task<Purchase?> GetByIdWithItemsAsync(int id)
        {
            return await _dbSet
                .Include(p => p.PurchaseItems)
                .FirstOrDefaultAsync(p => p.Id == id && p.Status != TT.Domain.Enums.DataStatus.Passive);
        }
        public async Task<Purchase?> GetByIdFullAsync(int id)
        {
            return await _dbSet
                .Include(p => p.Supplier)
                .Include(p => p.Customer)
                .Include(p => p.PurchaseItems)
                .FirstOrDefaultAsync(p => p.Id == id && p.Status != TT.Domain.Enums.DataStatus.Passive);
        }

        public async Task<bool> HasUnpaidDeferredPurchaseForItemAsync(string itemType, int itemId)
        {
            return await _dbSet
                .Where(p => p.IsDeferred && !p.IsPaid && !p.IsCancelled && p.Status != TT.Domain.Enums.DataStatus.Passive)
                .AnyAsync(p => p.PurchaseItems.Any(pi => pi.ItemType == itemType && pi.ItemId == itemId));
        }

        public async Task<decimal?> GetLastPurchasePriceForItemAsync(string itemType, int itemId)
        {
            return await _context.Set<PurchaseItem>()
                .Where(pi => pi.ItemType == itemType
                    && pi.ItemId == itemId
                    && pi.Purchase.Status != TT.Domain.Enums.DataStatus.Passive
                    && !pi.Purchase.IsCancelled)
                .OrderByDescending(pi => pi.Purchase.CreatedDate)
                .Select(pi => (decimal?)pi.UnitPrice)
                .FirstOrDefaultAsync();
        }
    }
}

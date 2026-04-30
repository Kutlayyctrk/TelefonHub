using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface IPurchaseRepository : IRepository<Purchase>
    {
        Task<Purchase?> GetByIdWithSupplierAsync(int id);
        Task<Purchase?> GetByIdWithItemsAsync(int id);
        Task<Purchase?> GetByIdFullAsync(int id);
        Task<bool> HasUnpaidDeferredPurchaseForItemAsync(string itemType, int itemId);
        Task<decimal?> GetLastPurchasePriceForItemAsync(string itemType, int itemId);
    }
}

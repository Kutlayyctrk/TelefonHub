using TT.Application.DTOs.Purchase;
using TT.Domain.Entities;

namespace TT.Application.Services
{
    public interface IPurchaseService
    {
        Task<PurchaseIndexModel> GetIndexModelAsync(int daysFilter = 3);
        Task MarkAsPaidAsync(int id);
        Task<PurchaseCreateModel> GetCreateModelAsync();
        Task<PurchaseDeviceResult> PurchaseDeviceAsync(PurchaseDeviceRequest request);
        Task<PurchaseDeviceResult> PurchaseBulkDeviceAsync(PurchaseBulkDeviceRequest request);
        Task<PurchaseDeviceResult> PurchaseNewDeviceAsync(PurchaseNewDeviceRequest request);
        Task<PurchaseDeviceResult> PurchaseBulkNewDeviceAsync(PurchaseBulkNewDeviceRequest request);
        Task<PurchaseStockResult> PurchaseStockAsync(PurchaseStockRequest request);
        Task<int> GetUpcomingPaymentCountAsync(int days = 7);
        Task MarkAsPaidWithRateAsync(int id, decimal rate);
        Task<bool> HasUnpaidUsdPurchasesAsync();
        Task<bool> HasUnpaidDeferredPurchasesAsync();
        Task<bool> HasUnpaidDeferredPurchaseForItemAsync(string itemType, int itemId);
        Task<decimal?> GetLastPurchasePriceForItemAsync(string itemType, int itemId);

        Task<Purchase?> GetByIdAsync(int id);
        Task<Dictionary<int, string>> ResolveItemNamesAsync(ICollection<PurchaseItem> items);
        Task DeletePurchaseAsync(int id);
        Task CancelPurchaseAsync(int id, string cancellationReason);
        Task RevertPurchaseCancellationAsync(int id);
        Task UpdatePurchaseDetailsAsync(int id, string? invoiceNumber, string? notes, decimal? exchangeRate = null);
        Task UpdatePurchaseItemsAsync(int purchaseId, int[] itemIds, int[] quantities, decimal[] unitPrices,
            string[]? newTypes = null, int[]? newItemIds = null, int[]? newQuantities = null, decimal[]? newUnitPrices = null);
        Task<decimal> GetPaidPurchaseTotalByDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc);
        Task<decimal> GetPaidPurchaseTotalByDateAsync(DateTime dateUtc);
    }
}

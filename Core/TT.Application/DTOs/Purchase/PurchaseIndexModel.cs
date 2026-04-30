using TT.Domain.Entities;

namespace TT.Application.DTOs.Purchase
{
    public class PurchaseIndexModel
    {
        public List<Domain.Entities.Purchase> UnpaidDeferredPurchases { get; set; } = [];
        public List<Domain.Entities.Purchase> Purchases { get; set; } = [];
        public List<Domain.Entities.Purchase> CancelledPurchases { get; set; } = [];
        public Dictionary<int, string> SupplierNames { get; set; } = [];
        public int DaysFilter { get; set; } = 3;
    }
}

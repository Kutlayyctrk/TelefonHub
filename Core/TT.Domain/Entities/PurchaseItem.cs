using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class PurchaseItem : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int PurchaseId { get; set; }
        public string ItemType { get; set; } // "Device", "Accessory", "Part"
        public int? ItemId { get; set; } // ID of the specific target item
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string Currency { get; set; } = "TL";

        public virtual Purchase Purchase { get; set; } = null!;
        public virtual Tenant Tenant { get; set; } = null!;
    }
}

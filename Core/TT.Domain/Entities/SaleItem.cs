using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class SaleItem : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int SaleId { get; set; }
        public string ItemType { get; set; } = "Device"; // "Device", "Accessory"
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalPrice { get; set; }
        public bool? IsSecondHand { get; set; } // null = Aksesuar veya eski kayýt, true = 2. El, false = Sýfýr

        // Navigation Properties
        public virtual Sale Sale { get; set; } = null!;
        public virtual Tenant Tenant { get; set; } = null!;
    }
}

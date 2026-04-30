using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class RepairItem : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int RepairId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; } // Kaç adet kullanıldı
        public decimal UnitPurchasePrice { get; set; } // O anki alış fiyatı (snapshot)

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Repair Repair { get; set; }
        public virtual Part Part { get; set; }
    }
}

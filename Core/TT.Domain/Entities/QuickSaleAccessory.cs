using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class QuickSaleAccessory : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int AccessoryId { get; set; }
        public int DisplayOrder { get; set; } // 1-5

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Accessory Accessory { get; set; } = null!;
    }
}

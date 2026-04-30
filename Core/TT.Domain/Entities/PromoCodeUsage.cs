using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class PromoCodeUsage : BaseEntity
    {
        public int PromoCodeId { get; set; }
        public int TenantId { get; set; }
        public DateTime UsedAt { get; set; }

        // Navigation
        public virtual PromoCode PromoCode { get; set; } = null!;
        public virtual Tenant Tenant { get; set; } = null!;
    }
}

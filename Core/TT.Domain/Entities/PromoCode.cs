using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class PromoCode : BaseEntity
    {
        public string Code { get; set; }
        public decimal DiscountPercent { get; set; } = 10;
        public bool IsActive { get; set; } = true;
        public int? MaxUsageCount { get; set; }
        public int CurrentUsageCount { get; set; }
        public DateTime? ExpiresAt { get; set; }

        // Navigation
        public virtual ICollection<PromoCodeUsage> Usages { get; set; } = new List<PromoCodeUsage>();
    }
}

using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class PushSubscription : BaseEntity
    {
        public int UserId { get; set; }
        public int? TenantId { get; set; }
        public string Endpoint { get; set; } = string.Empty;
        public string P256dh { get; set; } = string.Empty;
        public string Auth { get; set; } = string.Empty;

        // Navigation Properties
        public virtual ApplicationUser? User { get; set; }
        public virtual Tenant? Tenant { get; set; }
    }
}

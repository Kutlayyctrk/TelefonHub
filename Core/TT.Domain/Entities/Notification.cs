using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class Notification : BaseEntity
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public NotificationType Type { get; set; }
        public NotificationTargetType TargetType { get; set; }
        public int? TargetTenantId { get; set; }
        public int CreatedByUserId { get; set; }
        public TenantRole? TargetRole { get; set; }
        public string? Url { get; set; }

        // Navigation Properties
        public virtual Tenant? TargetTenant { get; set; }
        public virtual ApplicationUser? CreatedByUser { get; set; }
        public virtual ICollection<NotificationRead> NotificationReads { get; set; } = new List<NotificationRead>();
    }
}

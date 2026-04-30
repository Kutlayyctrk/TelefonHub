using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class SupportConversation : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Subject { get; set; } = default!;
        public SupportConversationStatus ConversationStatus { get; set; }
        public int CreatedByUserId { get; set; }
        public int? ClosedByUserId { get; set; }
        public DateTime? ClosedDate { get; set; }
        public DateTime LastMessageDate { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser CreatedByUser { get; set; } = null!;
        public virtual ApplicationUser? ClosedByUser { get; set; }
        public virtual ICollection<SupportMessage> Messages { get; set; } = new List<SupportMessage>();
    }
}

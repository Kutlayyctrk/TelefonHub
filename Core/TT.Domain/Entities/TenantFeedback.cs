using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class TenantFeedback : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int SubmittedByUserId { get; set; }
        public FeedbackType Type { get; set; }
        public string Message { get; set; }
        public FeedbackStatus FeedbackStatus { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser SubmittedByUser { get; set; } = null!;
    }
}

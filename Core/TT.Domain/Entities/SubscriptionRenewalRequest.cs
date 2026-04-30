using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class SubscriptionRenewalRequest : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string SelectedPlan { get; set; }
        public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
        public string? ReceiptFilePath { get; set; }
        public DateTime RequestDate { get; set; }
        public RenewalRequestStatus RequestStatus { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public string? RejectedReason { get; set; }
        public string? Notes { get; set; }
        public string? AppliedPromoCode { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
    }
}

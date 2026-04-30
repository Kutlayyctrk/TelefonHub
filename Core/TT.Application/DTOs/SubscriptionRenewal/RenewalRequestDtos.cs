using TT.Domain.Enums;

namespace TT.Application.DTOs.SubscriptionRenewal
{
    public class RenewalRequestCreateDto
    {
        public string SelectedPlan { get; set; }
        public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
        public string? Notes { get; set; }
        public string? PromoCode { get; set; }
    }

    public class RenewalRequestReadDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string? TenantCompanyName { get; set; }
        public string? TenantEmail { get; set; }
        public string SelectedPlan { get; set; } = string.Empty;
        public BillingPeriod BillingPeriod { get; set; }
        public string? ReceiptFilePath { get; set; }
        public DateTime RequestDate { get; set; }
        public RenewalRequestStatus RequestStatus { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime? RejectedDate { get; set; }
        public string? RejectedReason { get; set; }
        public string? Notes { get; set; }
        public string? AppliedPromoCode { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class RenewalRequestsDashboardDto
    {
        public int PendingCount { get; set; }
        public int ApprovedThisMonth { get; set; }
        public int RejectedThisMonth { get; set; }
        public List<RenewalRequestReadDto> Requests { get; set; } = new();
    }
}

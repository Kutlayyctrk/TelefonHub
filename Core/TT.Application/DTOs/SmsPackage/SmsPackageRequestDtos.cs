using TT.Domain.Enums;

namespace TT.Application.DTOs.SmsPackage
{
    public class SmsPackageRequestCreateDto
    {
        public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
        public string? Notes { get; set; }
    }

    public class SmsPackageRequestReadDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string? TenantCompanyName { get; set; }
        public string? TenantEmail { get; set; }
        public BillingPeriod BillingPeriod { get; set; }
        public string? ReceiptFilePath { get; set; }
        public DateTime RequestDate { get; set; }
        public RenewalRequestStatus RequestStatus { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime? RejectedDate { get; set; }
        public string? RejectedReason { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class SmsPackageRequestsDashboardDto
    {
        public int PendingCount { get; set; }
        public int ApprovedThisMonth { get; set; }
        public int RejectedThisMonth { get; set; }
        public List<SmsPackageRequestReadDto> Requests { get; set; } = new();
    }
}

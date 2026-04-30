using TT.Domain.Enums;

namespace TT.Application.Services
{
    public class TenantPaymentInfoDto
    {
        public string CompanyName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? OwnerSurname { get; set; }
        public string? IdentityNumber { get; set; }
    }

    public class TenantPaymentCallbackResult
    {
        public bool TenantFound { get; set; }
        public bool PaymentSuccess { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class SubscriptionInfoDto
    {
        public string CompanyName { get; set; } = "";
        public SubscriptionPlan Plan { get; set; }
        public DateTime TrialEndDate { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }

        public string PlanDisplayName { get; set; } = "";
        public decimal MonthlyPrice { get; set; }
        public decimal YearlyPrice { get; set; }
        public bool IsSubscriptionCancelled { get; set; }
        public string? IyzicoSubscriptionReferenceCode { get; set; }
        public int MaxUsers { get; set; }
        public int MaxCustomers { get; set; }
        public int MaxRepairs { get; set; }
        public bool HasReports { get; set; }
        public bool HasDetailedReports { get; set; }
        public bool HasExpenseManagement { get; set; }
        public bool HasStaffRoles { get; set; }
        public bool HasStaffGoals { get; set; }
        public bool PrioritySupport { get; set; }

        // SMS
        public bool SmsIncludedInPlan { get; set; }
        public bool HasSmsPackage { get; set; }
        public DateTime? SmsPackageStartDate { get; set; }
        public DateTime? SmsPackageEndDate { get; set; }
        public string? IyzicoSmsSubscriptionReferenceCode { get; set; }
        public bool IsSmsCancelled { get; set; }
    }
}

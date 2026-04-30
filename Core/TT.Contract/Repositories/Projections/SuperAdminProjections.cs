namespace TT.Contract.Repositories
{
    public class PassiveRecordResult
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public DateTime? PassiveDate { get; set; }
    }

    public class PromoCodeAnalyticsResult
    {
        public string Code { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
    }

    public class RecentTenantResult
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class ExpiringTrialResult
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime TrialEndDate { get; set; }
        public int DaysRemaining { get; set; }
    }

    public class ExpiredSubscriptionTenantResult
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime SubscriptionEndDate { get; set; }
    }

    public class ExpiredTrialTenantResult
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime TrialEndDate { get; set; }
    }
}

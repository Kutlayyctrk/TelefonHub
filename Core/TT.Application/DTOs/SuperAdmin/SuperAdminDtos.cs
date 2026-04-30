using TT.Domain.Enums;

namespace TT.Application.Services
{
    public class PassiveRecordsDashboardDto
    {
        public List<PassiveRecordDto> Records { get; set; } = [];
    }

    public class PassiveRecordDto
    {
        public int Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string TenantName { get; set; } = string.Empty;
        public DateTime? PassiveDate { get; set; }
    }

    public class SuperAdminDashboardDto
    {
        public int TotalTenants { get; set; }
        public int ActiveSubscriptions { get; set; }
        public int TrialUsers { get; set; }
        public int ExpiredTrials { get; set; }
        public int PendingRenewalRequests { get; set; }
        public int UnreadSupportChats { get; set; }

        // Chart data
        public List<string> TenantGrowthLabels { get; set; } = new();
        public List<int> TenantGrowthCounts { get; set; } = new();
        public int ChartActiveSubscriptions { get; set; }
        public int ChartInTrial { get; set; }
        public int ChartExpired { get; set; }

        // Tables
        public List<RecentTenantDto> RecentTenants { get; set; } = new();
        public List<ExpiringTrialDto> ExpiringTrials { get; set; } = new();
    }

    public class RecentTenantDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class ExpiringTrialDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime TrialEndDate { get; set; }
        public int DaysRemaining { get; set; }
    }

    public class TenantGrowthChartDto
    {
        public List<string> Labels { get; set; } = new();
        public List<int> Counts { get; set; } = new();
    }

    public class SuperAdminTenantDetailsDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        public BillingPeriod BillingPeriod { get; set; }
        public DateTime TrialStartDate { get; set; }
        public DateTime TrialEndDate { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }

        // SMS Package
        public bool HasSmsPackage { get; set; }
        public bool SmsIncludedInPlan { get; set; }
        public DateTime? SmsPackageStartDate { get; set; }
        public DateTime? SmsPackageEndDate { get; set; }
    }

    public class AdminReportsDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Revenue
        public decimal TotalRevenue { get; set; }
        public List<string> RevenueChartLabels { get; set; } = new();
        public List<decimal> RevenueChartValues { get; set; } = new();

        // Subscription Stats
        public int ActiveSubscribers { get; set; }
        public int MonthlySubscribers { get; set; }
        public int YearlySubscribers { get; set; }
        public int TrialUsers { get; set; }
        public int ExpiredUsers { get; set; }

        // Monthly Averages
        public decimal AvgNewSubscribersPerMonth { get; set; }
        public decimal AvgRevenuePerMonth { get; set; }

        // Per-User Revenue Table
        public List<TenantRevenueDto> TenantRevenues { get; set; } = new();

        // Plan Distribution
        public int PlanMonthlyCount { get; set; }
        public int PlanYearlyCount { get; set; }
        public int PlanTrialCount { get; set; }

        // Churn
        public int ChurnCount { get; set; }
        public List<ChurnedTenantDto> ChurnedTenants { get; set; } = new();

        // Promo Code Analytics
        public List<PromoCodeAnalyticsDto> PromoCodeAnalytics { get; set; } = new();
    }

    public class TenantRevenueDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Plan { get; set; } = string.Empty;
        public decimal AmountPaid { get; set; }
        public DateTime? PaymentDate { get; set; }
    }

    public class ChurnedTenantDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }
    }

    public class PromoCodeAnalyticsDto
    {
        public string Code { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public decimal TotalDiscountAmount { get; set; }
    }
}

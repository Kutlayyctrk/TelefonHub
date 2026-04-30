using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class SubscriptionPlanDefinition : BaseEntity
    {
        public SubscriptionPlan PlanType { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }

        // Pricing
        public decimal MonthlyPrice { get; set; }
        public decimal YearlyPrice { get; set; }

        // Trial
        public int TrialDays { get; set; } = 3;

        // Limits (0 = unlimited)
        public int MaxUsers { get; set; }
        public int MaxCustomers { get; set; }
        public int MaxRepairs { get; set; }
        public int MaxDevices { get; set; }

        // Feature Flags
        public bool HasReports { get; set; }
        public bool HasDetailedReports { get; set; }
        public bool HasExpenseManagement { get; set; }
        public bool HasStaffRoles { get; set; }
        public bool HasStaffGoals { get; set; }
        public bool PrioritySupport { get; set; }

        // Branch & Staff Limits (0 = unlimited)
        public int MaxBranches { get; set; } = 1;
        public int MaxSalesPersonnel { get; set; }

        // Feature Flags (new)
        public bool HasMobileBarcodeSales { get; set; }
        public bool HasSuspiciousTransaction { get; set; }

        // Monthly Quotas (0 = unlimited, null = not available)
        public int? MaxBarcodeLabels { get; set; }
        public int? MaxSMS { get; set; }
        public int? MaxPDFCatalogs { get; set; }
        public int? SmsPerBranch { get; set; }

        // Pricing (extra)
        public decimal ExtraBranchYearlyPrice { get; set; }

        // Iyzico integration
        public string? IyzicoPricingPlanReferenceCode { get; set; }
    }
}

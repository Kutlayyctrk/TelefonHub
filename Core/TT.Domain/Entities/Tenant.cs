using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class Tenant:BaseEntity
    {
        public string CompanyName { get; set; }
        public string? Slug { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }

        // Sahip Bilgileri (iyzico ödeme için)
        public string? OwnerSurname { get; set; }
        public string? IdentityNumber { get; set; }

        // Konum (Market modülü için)
        public string? City { get; set; }
        public string? District { get; set; }

        // Subscription
        public SubscriptionPlan Plan { get; set; }
        public BillingPeriod BillingPeriod { get; set; } = BillingPeriod.Monthly;
        public DateTime TrialStartDate { get; set; }
        public DateTime TrialEndDate { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }

        // Previous Subscription (to revert after leaving chain)
        public SubscriptionPlan? PreviousPlan { get; set; }
        public DateTime? PreviousSubscriptionStartDate { get; set; }
        public DateTime? PreviousSubscriptionEndDate { get; set; }

        // Plan Limits
        public int MaxRepairs { get; set; }
        public int MaxCustomers { get; set; }
        public int MaxUsers { get; set; }
        public int MaxDevices { get; set; }

        // Branch & Staff Limits (0 = unlimited)
        public int MaxBranches { get; set; } = 1;
        public int MaxSalesPersonnel { get; set; }

        // Feature Flags
        public bool HasReports { get; set; }
        public bool HasDetailedReports { get; set; }
        public bool HasExpenseManagement { get; set; }
        public bool HasStaffRoles { get; set; }
        public bool HasStaffGoals { get; set; }
        public bool PrioritySupport { get; set; }
        public bool HasMobileBarcodeSales { get; set; }
        public bool HasSuspiciousTransaction { get; set; }

        // Monthly Quotas (0 = unlimited, null = not available)
        public int? MaxBarcodeLabels { get; set; }
        public int? MaxSMS { get; set; }
        public int? MaxPDFCatalogs { get; set; }
        public int? SmsPerBranch { get; set; }

        // Pricing (extra)
        public decimal ExtraBranchYearlyPrice { get; set; }

        // SMS Package (separate subscription)
        public bool HasSmsPackage { get; set; }
        public DateTime? SmsPackageStartDate { get; set; }
        public DateTime? SmsPackageEndDate { get; set; }

        // When true, SMS is bundled with the subscription plan (new Ekip/Zincir subscribers)
        // When false, SMS must be purchased separately (legacy/existing subscribers)
        public bool SmsIncludedInPlan { get; set; }

        // Usage Tracking
        public int CurrentRepairsThisMonth { get; set; }
        public int CurrentBarcodesThisMonth { get; set; }
        public int CurrentSMSThisMonth { get; set; }
        public int CurrentPDFsThisMonth { get; set; }
        public DateTime? UsageResetDate { get; set; }

        // Iyzico Subscription
        public string? IyzicoSubscriptionReferenceCode { get; set; }
        public string? IyzicoCustomerReferenceCode { get; set; }
        public string? IyzicoPaymentToken { get; set; }
        public bool IsSubscriptionCancelled { get; set; }

        // Iyzico SMS Subscription
        public string? IyzicoSmsSubscriptionReferenceCode { get; set; }
        public string? IyzicoSmsPaymentToken { get; set; }
        public bool IsSmsCancelled { get; set; }

        // Plan Definition FK
        public int? SubscriptionPlanDefinitionId { get; set; }

        // Owner
        public int? OwnerUserId { get; set; }

        // TenantOwner (Multi-Branch Owner)
        public int? TenantOwnerId { get; set; }

        // Profit Visibility (for owned branches)
        public bool ManagerCanViewProfit { get; set; } = true;

        // Navigation Properties
        public virtual SubscriptionPlanDefinition? SubscriptionPlanDefinition { get; set; }
        public virtual TenantOwner? Owner { get; set; }
        public virtual ICollection<ApplicationUser> Users { get; set; }
        public virtual ICollection<Customer> Customers { get; set; }
        public virtual ICollection<Repair> Repairs { get; set; }
        public virtual ICollection<Part> Parts { get; set; }
        public virtual ICollection<PartCategory> PartCategories { get; set; }
        public virtual ICollection<DeviceBrand> DeviceBrands { get; set; }
        public virtual ICollection<DeviceModel> DeviceModels { get; set; }
        public virtual ICollection<Device> Devices { get; set; }
        public virtual ICollection<Accessory> Accessories { get; set; }
        public virtual ICollection<AccessoryCategory> AccessoryCategories { get; set; }
        public virtual ICollection<Supplier> Suppliers { get; set; }
        public virtual ICollection<Expense> Expenses { get; set; }
        public virtual ICollection<Purchase> Purchases { get; set; }
        public virtual ICollection<MarketListing> MarketListings { get; set; }
        public virtual ICollection<SupportConversation> SupportConversations { get; set; }

    }
}

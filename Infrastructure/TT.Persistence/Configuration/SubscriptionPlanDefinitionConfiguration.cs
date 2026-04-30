using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Persistence.Configuration
{
    public class SubscriptionPlanDefinitionConfiguration : BaseConfiguration<SubscriptionPlanDefinition>
    {
        public override void Configure(EntityTypeBuilder<SubscriptionPlanDefinition> builder)
        {
            base.Configure(builder);
            builder.ToTable("SubscriptionPlanDefinitions");

            builder.Property(x => x.Name).IsRequired().HasMaxLength(50);
            builder.Property(x => x.DisplayName).IsRequired().HasMaxLength(100);
            builder.Property(x => x.MonthlyPrice).HasColumnType("decimal(18,2)");
            builder.Property(x => x.YearlyPrice).HasColumnType("decimal(18,2)");

            builder.Property(x => x.ExtraBranchYearlyPrice).HasColumnType("decimal(18,2)");

            builder.HasIndex(x => x.PlanType).IsUnique();

            // Seed data
            builder.HasData(
                new SubscriptionPlanDefinition
                {
                    Id = 4,
                    PlanType = SubscriptionPlan.Trial,
                    Name = "Trial",
                    DisplayName = "Deneme",
                    MonthlyPrice = 0m,
                    YearlyPrice = 0m,
                    TrialDays = 3,
                    MaxUsers = 1,
                    MaxCustomers = 0,
                    MaxRepairs = 0,
                    MaxDevices = 0,
                    MaxBranches = 1,
                    MaxSalesPersonnel = 0,
                    HasReports = true,
                    HasDetailedReports = true,
                    HasExpenseManagement = true,
                    HasStaffRoles = false,
                    HasStaffGoals = false,
                    PrioritySupport = false,
                    HasMobileBarcodeSales = false,
                    HasSuspiciousTransaction = false,
                    MaxBarcodeLabels = 0,
                    MaxSMS = null,
                    MaxPDFCatalogs = 0,
                    SmsPerBranch = null,
                    ExtraBranchYearlyPrice = 0m,
                    CreatedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Status = DataStatus.Inserted
                },
                new SubscriptionPlanDefinition
                {
                    Id = 1,
                    PlanType = SubscriptionPlan.Solo,
                    Name = "Solo",
                    DisplayName = "Solo",
                    MonthlyPrice = 750m,
                    YearlyPrice = 5160m,
                    MaxUsers = 1,
                    MaxCustomers = 0,
                    MaxRepairs = 0,
                    MaxDevices = 0,
                    MaxBranches = 1,
                    MaxSalesPersonnel = 0,
                    HasReports = true,
                    HasDetailedReports = true,
                    HasExpenseManagement = true,
                    HasStaffRoles = false,
                    HasStaffGoals = false,
                    PrioritySupport = false,
                    HasMobileBarcodeSales = false,
                    HasSuspiciousTransaction = false,
                    MaxBarcodeLabels = 0,
                    MaxSMS = null,
                    MaxPDFCatalogs = 0,
                    SmsPerBranch = null,
                    ExtraBranchYearlyPrice = 0m,
                    CreatedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Status = DataStatus.Inserted
                },
                new SubscriptionPlanDefinition
                {
                    Id = 2,
                    PlanType = SubscriptionPlan.Ekip,
                    Name = "Ekip",
                    DisplayName = "Ekip",
                    MonthlyPrice = 900m,
                    YearlyPrice = 8170m,
                    MaxUsers = 3,
                    MaxCustomers = 0,
                    MaxRepairs = 0,
                    MaxDevices = 0,
                    MaxBranches = 1,
                    MaxSalesPersonnel = 1,
                    HasReports = true,
                    HasDetailedReports = true,
                    HasExpenseManagement = true,
                    HasStaffRoles = true,
                    HasStaffGoals = true,
                    PrioritySupport = true,
                    HasMobileBarcodeSales = true,
                    HasSuspiciousTransaction = false,
                    MaxBarcodeLabels = 0,
                    MaxSMS = 250,
                    MaxPDFCatalogs = 0,
                    SmsPerBranch = null,
                    ExtraBranchYearlyPrice = 0m,
                    CreatedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Status = DataStatus.Inserted
                },
                new SubscriptionPlanDefinition
                {
                    Id = 3,
                    PlanType = SubscriptionPlan.Zincir,
                    Name = "Zincir",
                    DisplayName = "Zincir",
                    MonthlyPrice = 2000m,
                    YearlyPrice = 15000m,
                    MaxUsers = 0,
                    MaxCustomers = 0,
                    MaxRepairs = 0,
                    MaxDevices = 0,
                    MaxBranches = 0,
                    MaxSalesPersonnel = 0,
                    HasReports = true,
                    HasDetailedReports = true,
                    HasExpenseManagement = true,
                    HasStaffRoles = true,
                    HasStaffGoals = true,
                    PrioritySupport = true,
                    HasMobileBarcodeSales = true,
                    HasSuspiciousTransaction = true,
                    MaxBarcodeLabels = 0,
                    MaxSMS = 0,
                    MaxPDFCatalogs = 0,
                    SmsPerBranch = 250,
                    ExtraBranchYearlyPrice = 1500m,
                    CreatedDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Status = DataStatus.Inserted
                }
            );
        }
    }
}

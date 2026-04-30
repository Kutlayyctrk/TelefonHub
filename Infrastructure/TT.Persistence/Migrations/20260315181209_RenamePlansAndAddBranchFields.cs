using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenamePlansAndAddBranchFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ExtraBranchYearlyPrice",
                table: "Tenants",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "HasMobileBarcodeSales",
                table: "Tenants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasSuspiciousTransaction",
                table: "Tenants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxBranches",
                table: "Tenants",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "MaxSalesPersonnel",
                table: "Tenants",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SmsPerBranch",
                table: "Tenants",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExtraBranchYearlyPrice",
                table: "SubscriptionPlanDefinitions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "HasMobileBarcodeSales",
                table: "SubscriptionPlanDefinitions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasSuspiciousTransaction",
                table: "SubscriptionPlanDefinitions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxBranches",
                table: "SubscriptionPlanDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxSalesPersonnel",
                table: "SubscriptionPlanDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SmsPerBranch",
                table: "SubscriptionPlanDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DisplayName", "ExtraBranchYearlyPrice", "HasDetailedReports", "HasExpenseManagement", "HasMobileBarcodeSales", "HasReports", "HasSuspiciousTransaction", "MaxBarcodeLabels", "MaxBranches", "MaxCustomers", "MaxPDFCatalogs", "MaxRepairs", "MaxSalesPersonnel", "MonthlyPrice", "Name", "SmsPerBranch", "Status", "YearlyPrice" },
                values: new object[] { "Solo", 0m, true, true, false, true, false, 0, 1, 0, 0, 0, 0, 430m, "Solo", null, 0, 5160m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DisplayName", "ExtraBranchYearlyPrice", "HasMobileBarcodeSales", "HasSuspiciousTransaction", "MaxBranches", "MaxSMS", "MaxSalesPersonnel", "MaxUsers", "MonthlyPrice", "Name", "SmsPerBranch", "YearlyPrice" },
                values: new object[] { "Ekip", 0m, true, false, 1, 250, 1, 3, 681m, "Ekip", null, 8170m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DisplayName", "ExtraBranchYearlyPrice", "HasMobileBarcodeSales", "HasSuspiciousTransaction", "MaxBranches", "MaxSalesPersonnel", "MonthlyPrice", "Name", "SmsPerBranch", "Status", "YearlyPrice" },
                values: new object[] { "Zincir", 1500m, true, true, 0, 0, 1250m, "Zincir", 250, 0, 15000m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "ExtraBranchYearlyPrice", "HasMobileBarcodeSales", "HasSuspiciousTransaction", "MaxBranches", "MaxSalesPersonnel", "SmsPerBranch" },
                values: new object[] { 0m, true, true, 1, 0, null });

            // ── Data migration: refresh paid tenants (Plan 1,2,3) with new plan snapshot ──
            migrationBuilder.Sql(@"
                UPDATE t SET
                    t.[MaxUsers]               = p.[MaxUsers],
                    t.[MaxCustomers]           = p.[MaxCustomers],
                    t.[MaxRepairs]             = p.[MaxRepairs],
                    t.[MaxDevices]             = p.[MaxDevices],
                    t.[MaxBranches]            = p.[MaxBranches],
                    t.[MaxSalesPersonnel]      = p.[MaxSalesPersonnel],
                    t.[HasReports]             = p.[HasReports],
                    t.[HasDetailedReports]     = p.[HasDetailedReports],
                    t.[HasExpenseManagement]   = p.[HasExpenseManagement],
                    t.[HasStaffRoles]          = p.[HasStaffRoles],
                    t.[HasStaffGoals]          = p.[HasStaffGoals],
                    t.[PrioritySupport]        = p.[PrioritySupport],
                    t.[HasMobileBarcodeSales]  = p.[HasMobileBarcodeSales],
                    t.[HasSuspiciousTransaction] = p.[HasSuspiciousTransaction],
                    t.[MaxBarcodeLabels]       = p.[MaxBarcodeLabels],
                    t.[MaxSMS]                 = p.[MaxSMS],
                    t.[MaxPDFCatalogs]         = p.[MaxPDFCatalogs],
                    t.[SmsPerBranch]           = p.[SmsPerBranch],
                    t.[ExtraBranchYearlyPrice] = p.[ExtraBranchYearlyPrice],
                    t.[SubscriptionPlanDefinitionId] = p.[Id]
                FROM [Tenants] t
                INNER JOIN [SubscriptionPlanDefinitions] p ON p.[PlanType] = t.[Plan]
                WHERE t.[Plan] IN (1, 2, 3)
                  AND t.[Status] <> 2;
            ");

            // ── Data migration: set Trial tenants' new feature flags ──
            migrationBuilder.Sql(@"
                UPDATE [Tenants] SET
                    [HasMobileBarcodeSales] = 1,
                    [HasSuspiciousTransaction] = 1
                WHERE [Plan] = 0 AND [Status] <> 2;
            ");

            // ── Data migration: rename legacy plan strings in renewal requests ──
            migrationBuilder.Sql("UPDATE [SubscriptionRenewalRequests] SET [SelectedPlan] = N'Ekip' WHERE [SelectedPlan] = N'Pro';");
            migrationBuilder.Sql("UPDATE [SubscriptionRenewalRequests] SET [SelectedPlan] = N'Solo' WHERE [SelectedPlan] = N'Basic';");
            migrationBuilder.Sql("UPDATE [SubscriptionRenewalRequests] SET [SelectedPlan] = N'Zincir' WHERE [SelectedPlan] = N'Enterprise';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExtraBranchYearlyPrice",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "HasMobileBarcodeSales",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "HasSuspiciousTransaction",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "MaxBranches",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "MaxSalesPersonnel",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "SmsPerBranch",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "ExtraBranchYearlyPrice",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.DropColumn(
                name: "HasMobileBarcodeSales",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.DropColumn(
                name: "HasSuspiciousTransaction",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.DropColumn(
                name: "MaxBranches",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.DropColumn(
                name: "MaxSalesPersonnel",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.DropColumn(
                name: "SmsPerBranch",
                table: "SubscriptionPlanDefinitions");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DisplayName", "HasDetailedReports", "HasExpenseManagement", "HasReports", "MaxBarcodeLabels", "MaxCustomers", "MaxPDFCatalogs", "MaxRepairs", "MonthlyPrice", "Name", "Status", "YearlyPrice" },
                values: new object[] { "Temel Plan", false, false, false, null, 100, null, 25, 349m, "Basic", 2, 3000m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DisplayName", "MaxSMS", "MaxUsers", "MonthlyPrice", "Name", "YearlyPrice" },
                values: new object[] { "TelefonHub Pro", 0, 0, 699m, "Pro", 4499m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DisplayName", "MonthlyPrice", "Name", "Status", "YearlyPrice" },
                values: new object[] { "Kurumsal Plan", 999m, "Enterprise", 2, 5500m });
        }
    }
}

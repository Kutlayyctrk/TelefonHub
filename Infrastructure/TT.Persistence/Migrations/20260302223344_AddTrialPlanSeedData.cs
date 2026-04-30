using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrialPlanSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SubscriptionPlanDefinitions",
                columns: new[] { "Id", "CreatedDate", "DisplayName", "HasDetailedReports", "HasExpenseManagement", "HasReports", "HasStaffGoals", "HasStaffRoles", "MaxBarcodeLabels", "MaxCustomers", "MaxDevices", "MaxPDFCatalogs", "MaxRepairs", "MaxSMS", "MaxUsers", "MonthlyPrice", "Name", "PassiveDate", "PlanType", "PrioritySupport", "Status", "TrialDays", "UpdatedDate", "YearlyPrice" },
                values: new object[] { 4, new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Deneme", true, true, true, true, true, 0, 0, 0, 0, 0, 0, 0, 0m, "Trial", null, 0, false, 0, 3, null, 0m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}

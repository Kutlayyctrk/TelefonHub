using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBillingPeriodSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BillingPeriod",
                table: "Tenants",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BillingPeriod",
                table: "SubscriptionRenewalRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "YearlyPrice",
                value: 4500m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BillingPeriod",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "BillingPeriod",
                table: "SubscriptionRenewalRequests");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "YearlyPrice",
                value: 4000m);
        }
    }
}

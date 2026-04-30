using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMonthlyPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyPrice",
                value: 645m);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyPrice",
                value: 860m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyPrice",
                value: 430m);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyPrice",
                value: 681m);
        }
    }
}

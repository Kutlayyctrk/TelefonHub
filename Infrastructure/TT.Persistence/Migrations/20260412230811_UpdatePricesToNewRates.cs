using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePricesToNewRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyPrice",
                value: 750m);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyPrice",
                value: 900m);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "MonthlyPrice",
                value: 2000m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "MonthlyPrice",
                value: 1250m);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIyzicoSubscriptionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IyzicoCustomerReferenceCode",
                table: "Tenants",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IyzicoPaymentToken",
                table: "Tenants",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IyzicoSubscriptionReferenceCode",
                table: "Tenants",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IyzicoPricingPlanReferenceCode",
                table: "SubscriptionPlanDefinitions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "IyzicoPricingPlanReferenceCode",
                value: null);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "IyzicoPricingPlanReferenceCode",
                value: null);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "IyzicoPricingPlanReferenceCode",
                value: null);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 4,
                column: "IyzicoPricingPlanReferenceCode",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IyzicoCustomerReferenceCode",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "IyzicoPaymentToken",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "IyzicoSubscriptionReferenceCode",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "IyzicoPricingPlanReferenceCode",
                table: "SubscriptionPlanDefinitions");
        }
    }
}

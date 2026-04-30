using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDevicePurchaseDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BatteryPercentage",
                table: "Devices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DevicePhoto1Url",
                table: "Devices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DevicePhoto2Url",
                table: "Devices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasBox",
                table: "Devices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasInvoice",
                table: "Devices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "UsageStatus",
                table: "Devices",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BatteryPercentage",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "DevicePhoto1Url",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "DevicePhoto2Url",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "HasBox",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "HasInvoice",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "UsageStatus",
                table: "Devices");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixAccessoryDescriptionNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // InitialCreate created these columns as NOT NULL but the domain model
            // declares them as string? (nullable). Fix DB to match.

            // Accessories.Description
            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Accessories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            // Repairs.DeviceColor
            migrationBuilder.AlterColumn<string>(
                name: "DeviceColor",
                table: "Repairs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            // Devices.IMEI — drop dependent unique index first
            migrationBuilder.DropIndex(
                name: "IX_Devices_IMEI",
                table: "Devices");

            migrationBuilder.AlterColumn<string>(
                name: "IMEI",
                table: "Devices",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            // Recreate the unique filtered index
            migrationBuilder.CreateIndex(
                name: "IX_Devices_IMEI",
                table: "Devices",
                column: "IMEI",
                unique: true,
                filter: "[IMEI] IS NOT NULL AND [IMEI] <> ''");

            // Devices.Condition
            migrationBuilder.AlterColumn<string>(
                name: "Condition",
                table: "Devices",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Accessories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DeviceColor",
                table: "Repairs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "IX_Devices_IMEI",
                table: "Devices");

            migrationBuilder.AlterColumn<string>(
                name: "IMEI",
                table: "Devices",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devices_IMEI",
                table: "Devices",
                column: "IMEI",
                unique: true,
                filter: "[IMEI] IS NOT NULL AND [IMEI] <> ''");

            migrationBuilder.AlterColumn<string>(
                name: "Condition",
                table: "Devices",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10,
                oldNullable: true);
        }
    }
}

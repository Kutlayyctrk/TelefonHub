using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameSecondHandDeviceToDevice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rename table (preserves data)
            migrationBuilder.RenameTable(
                name: "SecondHandDevices",
                newName: "Devices");

            // Rename PK
            migrationBuilder.RenameIndex(
                name: "PK_SecondHandDevices",
                table: "Devices",
                newName: "PK_Devices");

            // Rename FK constraints
            migrationBuilder.Sql("EXEC sp_rename N'FK_SecondHandDevices_DeviceBrands_BrandId', N'FK_Devices_DeviceBrands_BrandId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_SecondHandDevices_DeviceModels_ModelId', N'FK_Devices_DeviceModels_ModelId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_SecondHandDevices_Tenants_TenantId', N'FK_Devices_Tenants_TenantId', N'OBJECT';");

            // Rename indexes
            migrationBuilder.RenameIndex(
                name: "IX_SecondHandDevices_BrandId",
                table: "Devices",
                newName: "IX_Devices_BrandId");

            migrationBuilder.RenameIndex(
                name: "IX_SecondHandDevices_IMEI",
                table: "Devices",
                newName: "IX_Devices_IMEI");

            migrationBuilder.RenameIndex(
                name: "IX_SecondHandDevices_IsSold",
                table: "Devices",
                newName: "IX_Devices_IsSold");

            migrationBuilder.RenameIndex(
                name: "IX_SecondHandDevices_ModelId",
                table: "Devices",
                newName: "IX_Devices_ModelId");

            migrationBuilder.RenameIndex(
                name: "IX_SecondHandDevices_TenantId",
                table: "Devices",
                newName: "IX_Devices_TenantId");

            // Add new IsSecondHand column (default true for all existing records)
            migrationBuilder.AddColumn<bool>(
                name: "IsSecondHand",
                table: "Devices",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // Create index on IsSecondHand
            migrationBuilder.CreateIndex(
                name: "IX_Devices_IsSecondHand",
                table: "Devices",
                column: "IsSecondHand");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop IsSecondHand index and column
            migrationBuilder.DropIndex(
                name: "IX_Devices_IsSecondHand",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "IsSecondHand",
                table: "Devices");

            // Rename indexes back
            migrationBuilder.RenameIndex(
                name: "IX_Devices_TenantId",
                table: "Devices",
                newName: "IX_SecondHandDevices_TenantId");

            migrationBuilder.RenameIndex(
                name: "IX_Devices_ModelId",
                table: "Devices",
                newName: "IX_SecondHandDevices_ModelId");

            migrationBuilder.RenameIndex(
                name: "IX_Devices_IsSold",
                table: "Devices",
                newName: "IX_SecondHandDevices_IsSold");

            migrationBuilder.RenameIndex(
                name: "IX_Devices_IMEI",
                table: "Devices",
                newName: "IX_SecondHandDevices_IMEI");

            migrationBuilder.RenameIndex(
                name: "IX_Devices_BrandId",
                table: "Devices",
                newName: "IX_SecondHandDevices_BrandId");

            // Rename FK constraints back
            migrationBuilder.Sql("EXEC sp_rename N'FK_Devices_Tenants_TenantId', N'FK_SecondHandDevices_Tenants_TenantId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_Devices_DeviceModels_ModelId', N'FK_SecondHandDevices_DeviceModels_ModelId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'FK_Devices_DeviceBrands_BrandId', N'FK_SecondHandDevices_DeviceBrands_BrandId', N'OBJECT';");

            // Rename PK back
            migrationBuilder.RenameIndex(
                name: "PK_Devices",
                table: "Devices",
                newName: "PK_SecondHandDevices");

            // Rename table back
            migrationBuilder.RenameTable(
                name: "Devices",
                newName: "SecondHandDevices");
        }
    }
}

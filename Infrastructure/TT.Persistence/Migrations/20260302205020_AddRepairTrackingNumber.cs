using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRepairTrackingNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RepairTrackingNumber",
                table: "Repairs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repairs_TenantId_RepairTrackingNumber",
                table: "Repairs",
                columns: new[] { "TenantId", "RepairTrackingNumber" },
                unique: true,
                filter: "[RepairTrackingNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Repairs_TenantId_RepairTrackingNumber",
                table: "Repairs");

            migrationBuilder.DropColumn(
                name: "RepairTrackingNumber",
                table: "Repairs");
        }
    }
}

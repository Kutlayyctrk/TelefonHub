using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixRepairItemTenantAndRemoveLaborCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LaborCost",
                table: "Repairs");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "RepairItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Backfill TenantId from parent Repair for existing records
            migrationBuilder.Sql(@"
                UPDATE ri
                SET ri.TenantId = r.TenantId
                FROM RepairItems ri
                INNER JOIN Repairs r ON ri.RepairId = r.Id
                WHERE ri.TenantId = 0
            ");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "DisplayName",
                value: "TelefonHub Pro");

            migrationBuilder.CreateIndex(
                name: "IX_RepairItems_TenantId",
                table: "RepairItems",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_RepairItems_Tenants_TenantId",
                table: "RepairItems",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RepairItems_Tenants_TenantId",
                table: "RepairItems");

            migrationBuilder.DropIndex(
                name: "IX_RepairItems_TenantId",
                table: "RepairItems");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "RepairItems");

            migrationBuilder.AddColumn<decimal>(
                name: "LaborCost",
                table: "Repairs",
                type: "money",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "DisplayName",
                value: "TelefonPark Pro");
        }
    }
}

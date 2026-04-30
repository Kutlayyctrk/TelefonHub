using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveRepairPriceToRepairEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Add RepairPrice column to Repairs (default 0)
            migrationBuilder.AddColumn<decimal>(
                name: "RepairPrice",
                table: "Repairs",
                type: "money",
                nullable: false,
                defaultValue: 0m);

            // Step 2: Backfill RepairPrice from existing RepairItems + LaborCost
            // RepairPrice = SUM(ri.Quantity * ri.UnitSalePrice) + r.LaborCost
            // This preserves all existing pricing data before dropping UnitSalePrice.
            migrationBuilder.Sql(@"
                UPDATE r
                SET r.RepairPrice = ISNULL(sub.PartsSaleTotal, 0) + r.LaborCost
                FROM [Repairs] r
                LEFT JOIN (
                    SELECT ri.RepairId, SUM(ri.Quantity * ri.UnitSalePrice) AS PartsSaleTotal
                    FROM [RepairItems] ri
                    GROUP BY ri.RepairId
                ) sub ON sub.RepairId = r.Id;
            ");

            // Step 3: Drop UnitSalePrice column from RepairItems
            migrationBuilder.DropColumn(
                name: "UnitSalePrice",
                table: "RepairItems");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Step 1: Re-add UnitSalePrice column to RepairItems (default 0)
            migrationBuilder.AddColumn<decimal>(
                name: "UnitSalePrice",
                table: "RepairItems",
                type: "money",
                nullable: false,
                defaultValue: 0m);

            // Step 2: Drop RepairPrice column from Repairs
            migrationBuilder.DropColumn(
                name: "RepairPrice",
                table: "Repairs");
        }
    }
}

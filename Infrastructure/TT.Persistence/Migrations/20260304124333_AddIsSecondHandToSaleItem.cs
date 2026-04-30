using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIsSecondHandToSaleItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSecondHand",
                table: "SaleItems",
                type: "bit",
                nullable: true);

            // Backfill: Mevcut Device türündeki SaleItem kayıtlarına Device tablosundan IsSecondHand değerini yaz
            migrationBuilder.Sql(@"
                UPDATE si
                SET si.IsSecondHand = d.IsSecondHand
                FROM SaleItems si
                INNER JOIN Devices d ON si.ItemId = d.Id
                WHERE si.ItemType = 'Device' AND si.IsSecondHand IS NULL
            ", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSecondHand",
                table: "SaleItems");
        }
    }
}

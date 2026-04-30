using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBarcodeSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BarcodeNumber",
                table: "Parts",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BarcodeNumber",
                table: "Devices",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BarcodeNumber",
                table: "Accessories",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BarcodeSequences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LastNumber = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BarcodeSequences", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Parts_BarcodeNumber",
                table: "Parts",
                column: "BarcodeNumber",
                unique: true,
                filter: "[BarcodeNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_BarcodeNumber",
                table: "Devices",
                column: "BarcodeNumber",
                unique: true,
                filter: "[BarcodeNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_BarcodeNumber",
                table: "Accessories",
                column: "BarcodeNumber",
                unique: true,
                filter: "[BarcodeNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarcodeSequences");

            migrationBuilder.DropIndex(
                name: "IX_Parts_BarcodeNumber",
                table: "Parts");

            migrationBuilder.DropIndex(
                name: "IX_Devices_BarcodeNumber",
                table: "Devices");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_BarcodeNumber",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "BarcodeNumber",
                table: "Parts");

            migrationBuilder.DropColumn(
                name: "BarcodeNumber",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "BarcodeNumber",
                table: "Accessories");
        }
    }
}

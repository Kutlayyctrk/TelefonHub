using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketListingSoldFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSold",
                table: "MarketListings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SoldAt",
                table: "MarketListings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketListings_IsSold_SoldAt",
                table: "MarketListings",
                columns: new[] { "IsSold", "SoldAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MarketListings_IsSold_SoldAt",
                table: "MarketListings");

            migrationBuilder.DropColumn(
                name: "IsSold",
                table: "MarketListings");

            migrationBuilder.DropColumn(
                name: "SoldAt",
                table: "MarketListings");
        }
    }
}

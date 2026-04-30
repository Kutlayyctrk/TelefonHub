using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSellerIdPhotosFromDevices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SellerIdBackPhotoUrl",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "SellerIdFrontPhotoUrl",
                table: "Devices");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SellerIdBackPhotoUrl",
                table: "Devices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SellerIdFrontPhotoUrl",
                table: "Devices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}

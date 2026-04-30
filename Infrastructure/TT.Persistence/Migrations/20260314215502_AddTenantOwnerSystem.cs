using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantOwnerSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TenantOwnerId",
                table: "Tenants",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TenantOwnerId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TenantOwners",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PassiveDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantOwners", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantOwners_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_TenantOwnerId",
                table: "Tenants",
                column: "TenantOwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TenantOwnerId",
                table: "AspNetUsers",
                column: "TenantOwnerId",
                unique: true,
                filter: "[TenantOwnerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TenantOwners_UserId",
                table: "TenantOwners",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_TenantOwners_TenantOwnerId",
                table: "AspNetUsers",
                column: "TenantOwnerId",
                principalTable: "TenantOwners",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_TenantOwners_TenantOwnerId",
                table: "Tenants",
                column: "TenantOwnerId",
                principalTable: "TenantOwners",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_TenantOwners_TenantOwnerId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_TenantOwners_TenantOwnerId",
                table: "Tenants");

            migrationBuilder.DropTable(
                name: "TenantOwners");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_TenantOwnerId",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_TenantOwnerId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TenantOwnerId",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "TenantOwnerId",
                table: "AspNetUsers");
        }
    }
}

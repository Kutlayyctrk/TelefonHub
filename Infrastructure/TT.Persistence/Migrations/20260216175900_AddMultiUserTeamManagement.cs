using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiUserTeamManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerUserId",
                table: "Tenants",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TenantRole",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Set all existing tenant users to Yonetici (1)
            migrationBuilder.Sql("UPDATE AspNetUsers SET TenantRole = 1 WHERE TenantId IS NOT NULL");

            // Set OwnerUserId for existing tenants (first user per tenant)
            migrationBuilder.Sql(@"
                UPDATE t SET t.OwnerUserId = u.Id
                FROM Tenants t
                CROSS APPLY (
                    SELECT TOP 1 Id FROM AspNetUsers
                    WHERE TenantId = t.Id AND TenantId IS NOT NULL
                    ORDER BY CreatedDate ASC
                ) u
                WHERE t.OwnerUserId IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_CreatedByUserId",
                table: "AspNetUsers",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_CreatedByUserId",
                table: "AspNetUsers",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_CreatedByUserId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_CreatedByUserId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastLoginDate",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TenantRole",
                table: "AspNetUsers");
        }
    }
}

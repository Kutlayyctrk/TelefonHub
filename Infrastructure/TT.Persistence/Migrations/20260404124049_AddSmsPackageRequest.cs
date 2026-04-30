using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSmsPackageRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasSmsPackage",
                table: "Tenants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SmsPackageEndDate",
                table: "Tenants",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SmsPackageStartDate",
                table: "Tenants",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SmsPackageRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BillingPeriod = table.Column<int>(type: "int", nullable: false),
                    ReceiptFilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestStatus = table.Column<int>(type: "int", nullable: false),
                    ApprovedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectedReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PassiveDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsPackageRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmsPackageRequests_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SmsPackageRequests_RequestStatus",
                table: "SmsPackageRequests",
                column: "RequestStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SmsPackageRequests_TenantId",
                table: "SmsPackageRequests",
                column: "TenantId");

            // Reset SMS quotas for all existing tenants — SMS now requires a separate package purchase
            migrationBuilder.Sql("UPDATE Tenants SET MaxSMS = NULL, SmsPerBranch = NULL, HasSmsPackage = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmsPackageRequests");

            migrationBuilder.DropColumn(
                name: "HasSmsPackage",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "SmsPackageEndDate",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "SmsPackageStartDate",
                table: "Tenants");
        }
    }
}

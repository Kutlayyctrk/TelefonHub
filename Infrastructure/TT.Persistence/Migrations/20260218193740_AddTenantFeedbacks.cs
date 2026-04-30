using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantFeedbacks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TenantFeedbacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    SubmittedByUserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FeedbackStatus = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PassiveDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantFeedbacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantFeedbacks_AspNetUsers_SubmittedByUserId",
                        column: x => x.SubmittedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TenantFeedbacks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "Status",
                value: 2);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DisplayName", "HasDetailedReports", "HasStaffGoals", "MaxBarcodeLabels", "MaxPDFCatalogs", "MaxSMS", "MaxUsers", "MonthlyPrice", "PrioritySupport", "YearlyPrice" },
                values: new object[] { "TamirTown Pro", true, true, 0, 0, 0, 0, 699m, true, 4499m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "Status",
                value: 2);

            migrationBuilder.CreateIndex(
                name: "IX_TenantFeedbacks_FeedbackStatus",
                table: "TenantFeedbacks",
                column: "FeedbackStatus");

            migrationBuilder.CreateIndex(
                name: "IX_TenantFeedbacks_SubmittedByUserId",
                table: "TenantFeedbacks",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantFeedbacks_TenantId",
                table: "TenantFeedbacks",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantFeedbacks_Type",
                table: "TenantFeedbacks",
                column: "Type");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantFeedbacks");

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "Status",
                value: 0);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DisplayName", "HasDetailedReports", "HasStaffGoals", "MaxBarcodeLabels", "MaxPDFCatalogs", "MaxSMS", "MaxUsers", "MonthlyPrice", "PrioritySupport", "YearlyPrice" },
                values: new object[] { "Profesyonel Plan", false, false, 50, 10, 25, 3, 529m, false, 4500m });

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "Status",
                value: 0);
        }
    }
}

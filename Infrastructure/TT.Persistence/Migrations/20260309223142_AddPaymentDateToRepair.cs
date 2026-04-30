using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentDateToRepair : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDate",
                table: "Repairs",
                type: "datetime2",
                nullable: true);

            // Backfill PaymentDate for existing paid repairs (idempotent — only updates rows where PaymentDate IS NULL)
            // Uses COALESCE to pick the best available date: CompletedDate > DeliveredDate > CreatedDate
            migrationBuilder.Sql(@"
                UPDATE [Repairs]
                SET [PaymentDate] = COALESCE([CompletedDate], [DeliveredDate], [CreatedDate])
                WHERE [PaymentStatus] <> 0
                  AND [PaymentDate] IS NULL
                  AND [RepairStatus] <> 5;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Repairs_PaymentDate",
                table: "Repairs",
                column: "PaymentDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Repairs_PaymentDate",
                table: "Repairs");

            migrationBuilder.DropColumn(
                name: "PaymentDate",
                table: "Repairs");
        }
    }
}

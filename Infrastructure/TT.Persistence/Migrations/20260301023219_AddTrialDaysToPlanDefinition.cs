using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrialDaysToPlanDefinition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TrialDays",
                table: "SubscriptionPlanDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "TrialDays",
                value: 3);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "TrialDays",
                value: 3);

            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "TrialDays",
                value: 3);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TrialDays",
                table: "SubscriptionPlanDefinitions");
        }
    }
}

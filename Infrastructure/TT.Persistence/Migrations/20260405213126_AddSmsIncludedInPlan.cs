using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSmsIncludedInPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SmsIncludedInPlan",
                table: "Tenants",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SmsIncludedInPlan",
                table: "Tenants");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleCancellationPending : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCancellationPending",
                table: "Sales",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCancellationPending",
                table: "Sales");
        }
    }
}

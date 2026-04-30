using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrialMatchesSoloLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "HasMobileBarcodeSales", "HasStaffGoals", "HasStaffRoles", "HasSuspiciousTransaction", "MaxSMS", "MaxUsers" },
                values: new object[] { false, false, false, false, null, 1 });

            // Data migration: restrict existing Trial tenants to Solo-level limits
            migrationBuilder.Sql(@"
                UPDATE [Tenants] SET
                    [MaxUsers] = 1,
                    [MaxSalesPersonnel] = 0,
                    [HasStaffRoles] = 0,
                    [HasStaffGoals] = 0,
                    [HasMobileBarcodeSales] = 0,
                    [HasSuspiciousTransaction] = 0,
                    [MaxSMS] = NULL
                WHERE [Plan] = 0 AND [Status] <> 2;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlanDefinitions",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "HasMobileBarcodeSales", "HasStaffGoals", "HasStaffRoles", "HasSuspiciousTransaction", "MaxSMS", "MaxUsers" },
                values: new object[] { true, true, true, true, 0, 0 });
        }
    }
}

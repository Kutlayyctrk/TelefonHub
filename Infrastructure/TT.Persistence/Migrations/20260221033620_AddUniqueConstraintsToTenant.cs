using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraintsToTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Robust Tenant Merging Logic: 
            // 1. Identify duplicates by Phone or Email.
            // 2. Reassign all related records to the earliest Tenant record (MIN(Id)).
            // 3. Delete the redundant Tenant records.

            var tables = new[] { 
                "Accessories", "AccessoryCategories", "AspNetUsers", "Customers", 
                "Devices", "DeviceBrands", "DeviceModels", "Expenses", 
                "Parts", "PartCategories", "Purchases", "Repairs", 
                "SubscriptionRenewalRequests", "PromoCodeUsages", "TenantFeedbacks"
            };

            foreach (var table in tables)
            {
                // Update by Phone
                migrationBuilder.Sql($@"
                    UPDATE {table} SET TenantId = t.KeptId
                    FROM {table}
                    JOIN (
                        SELECT Phone, MIN(Id) as KeptId FROM Tenants WHERE Phone IS NOT NULL AND Phone <> '' GROUP BY Phone HAVING COUNT(*) > 1
                    ) t ON (SELECT Phone FROM Tenants t2 WHERE t2.Id = {table}.TenantId) = t.Phone
                    WHERE {table}.TenantId <> t.KeptId");

                // Update by Email
                migrationBuilder.Sql($@"
                    UPDATE {table} SET TenantId = t.KeptId
                    FROM {table}
                    JOIN (
                        SELECT Email, MIN(Id) as KeptId FROM Tenants WHERE Email IS NOT NULL AND Email <> '' GROUP BY Email HAVING COUNT(*) > 1
                    ) t ON (SELECT Email FROM Tenants t2 WHERE t2.Id = {table}.TenantId) = t.Email
                    WHERE {table}.TenantId <> t.KeptId");
            }

            // Cleanup notifications specially (TargetTenantId)
            migrationBuilder.Sql(@"
                UPDATE Notifications SET TargetTenantId = t.KeptId
                FROM Notifications
                JOIN (SELECT Phone, MIN(Id) as KeptId FROM Tenants WHERE Phone IS NOT NULL GROUP BY Phone HAVING COUNT(*) > 1) t 
                ON (SELECT Phone FROM Tenants t2 WHERE t2.Id = Notifications.TargetTenantId) = t.Phone
                WHERE Notifications.TargetTenantId IS NOT NULL AND Notifications.TargetTenantId <> t.KeptId");

            // Finally delete redundant tenants
            migrationBuilder.Sql("DELETE FROM Tenants WHERE Id NOT IN (SELECT MIN(Id) FROM Tenants GROUP BY Email)");
            migrationBuilder.Sql("DELETE FROM Tenants WHERE Id NOT IN (SELECT MIN(Id) FROM Tenants GROUP BY Phone)");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Email",
                table: "Tenants",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Phone",
                table: "Tenants",
                column: "Phone",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tenants_Email",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_Phone",
                table: "Tenants");
        }
    }
}

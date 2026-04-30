using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceUsageStatusWithStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UsageStatus",
                table: "Devices",
                newName: "Storage");

            // Data migration: Extract storage sizes from DeviceModel names
            // Pattern matches common storage suffixes like "256GB", "128 GB", "1TB", "1 TB"
            // and moves them to the Storage column on the Device, then cleans the model name.
            migrationBuilder.Sql(@"
                UPDATE d
                SET d.Storage = RTRIM(LTRIM(
                    CASE
                        WHEN m.Name LIKE '%[0-9]TB%' THEN
                            SUBSTRING(m.Name,
                                PATINDEX('%[0-9]TB%', m.Name),
                                PATINDEX('%TB%', SUBSTRING(m.Name, PATINDEX('%[0-9]TB%', m.Name), LEN(m.Name))) + 2)
                        WHEN m.Name LIKE '%[0-9]GB%' THEN
                            SUBSTRING(m.Name,
                                PATINDEX('%[0-9]GB%', m.Name),
                                PATINDEX('%GB%', SUBSTRING(m.Name, PATINDEX('%[0-9]GB%', m.Name), LEN(m.Name))) + 2)
                        WHEN m.Name LIKE '%[0-9] TB%' THEN
                            REPLACE(SUBSTRING(m.Name,
                                PATINDEX('%[0-9] TB%', m.Name),
                                PATINDEX('% TB%', SUBSTRING(m.Name, PATINDEX('%[0-9] TB%', m.Name), LEN(m.Name))) + 3), ' ', '')
                        WHEN m.Name LIKE '%[0-9] GB%' THEN
                            REPLACE(SUBSTRING(m.Name,
                                PATINDEX('%[0-9] GB%', m.Name),
                                PATINDEX('% GB%', SUBSTRING(m.Name, PATINDEX('%[0-9] GB%', m.Name), LEN(m.Name))) + 3), ' ', '')
                        ELSE NULL
                    END))
                FROM Devices d
                INNER JOIN DeviceModels m ON d.ModelId = m.Id
                WHERE d.Storage IS NULL
                  AND (m.Name LIKE '%[0-9]GB%' OR m.Name LIKE '%[0-9]TB%'
                    OR m.Name LIKE '%[0-9] GB%' OR m.Name LIKE '%[0-9] TB%');
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Storage",
                table: "Devices",
                newName: "UsageStatus");
        }
    }
}

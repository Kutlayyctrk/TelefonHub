using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CleanStorageFromDeviceModelNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Strip storage capacity patterns from DeviceModel names.
            //         Explicit REPLACE for each known storage size, largest first
            //         to avoid partial matches (e.g. "512GB" before "12GB").
            migrationBuilder.Sql(@"
                -- Remove storage patterns (no space)
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '2TB', '')))   WHERE Name LIKE '%2TB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '1TB', '')))   WHERE Name LIKE '%1TB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '512GB', ''))) WHERE Name LIKE '%512GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '256GB', ''))) WHERE Name LIKE '%256GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '128GB', ''))) WHERE Name LIKE '%128GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '64GB', '')))  WHERE Name LIKE '%64GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '32GB', '')))  WHERE Name LIKE '%32GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '16GB', '')))  WHERE Name LIKE '%16GB%';

                -- Remove storage patterns (with space)
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '2 TB', '')))   WHERE Name LIKE '%2 TB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '1 TB', '')))   WHERE Name LIKE '%1 TB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '512 GB', ''))) WHERE Name LIKE '%512 GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '256 GB', ''))) WHERE Name LIKE '%256 GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '128 GB', ''))) WHERE Name LIKE '%128 GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '64 GB', '')))  WHERE Name LIKE '%64 GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '32 GB', '')))  WHERE Name LIKE '%32 GB%';
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(REPLACE(Name, '16 GB', '')))  WHERE Name LIKE '%16 GB%';

                -- Collapse any double spaces left behind
                WHILE EXISTS (SELECT 1 FROM DeviceModels WHERE Name LIKE '%  %')
                BEGIN
                    UPDATE DeviceModels SET Name = REPLACE(Name, '  ', ' ') WHERE Name LIKE '%  %';
                END

                -- Final trim
                UPDATE DeviceModels SET Name = RTRIM(LTRIM(Name)) WHERE Name <> RTRIM(LTRIM(Name));
            ");

            // Step 2: Merge duplicate models.
            //         For each (TenantId, BrandId, Name) group with multiple rows,
            //         keep the one with the lowest Id (survivor) and re-point all
            //         FK references from duplicates to the survivor.

            // Re-point Devices.ModelId
            migrationBuilder.Sql(@"
                UPDATE d
                SET d.ModelId = survivor.SurvivorId
                FROM Devices d
                INNER JOIN DeviceModels dm ON d.ModelId = dm.Id
                INNER JOIN (
                    SELECT TenantId, BrandId, Name, MIN(Id) AS SurvivorId
                    FROM DeviceModels
                    GROUP BY TenantId, BrandId, Name
                    HAVING COUNT(*) > 1
                ) survivor ON dm.TenantId = survivor.TenantId
                           AND dm.BrandId = survivor.BrandId
                           AND dm.Name = survivor.Name
                WHERE dm.Id <> survivor.SurvivorId;
            ");

            // Re-point Repairs.DeviceModelId
            migrationBuilder.Sql(@"
                UPDATE r
                SET r.DeviceModelId = survivor.SurvivorId
                FROM Repairs r
                INNER JOIN DeviceModels dm ON r.DeviceModelId = dm.Id
                INNER JOIN (
                    SELECT TenantId, BrandId, Name, MIN(Id) AS SurvivorId
                    FROM DeviceModels
                    GROUP BY TenantId, BrandId, Name
                    HAVING COUNT(*) > 1
                ) survivor ON dm.TenantId = survivor.TenantId
                           AND dm.BrandId = survivor.BrandId
                           AND dm.Name = survivor.Name
                WHERE dm.Id <> survivor.SurvivorId;
            ");

            // Step 3: Delete the now-orphaned duplicate model rows.
            migrationBuilder.Sql(@"
                DELETE dm
                FROM DeviceModels dm
                INNER JOIN (
                    SELECT TenantId, BrandId, Name, MIN(Id) AS SurvivorId
                    FROM DeviceModels
                    GROUP BY TenantId, BrandId, Name
                    HAVING COUNT(*) > 1
                ) survivor ON dm.TenantId = survivor.TenantId
                           AND dm.BrandId = survivor.BrandId
                           AND dm.Name = survivor.Name
                WHERE dm.Id <> survivor.SurvivorId;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data-only migration â€” cannot be reversed automatically.
            // The original model names with storage suffixes are lost after this migration.
        }
    }
}

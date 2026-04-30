using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexToBrandsAndModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ADIM 1: Mükerrer markaları temizle — modelleri önce "primary" markaya bağla
            migrationBuilder.Sql(@"
                UPDATE DeviceModels 
                SET BrandId = bm.MinId
                FROM DeviceModels dm
                INNER JOIN DeviceBrands db ON dm.BrandId = db.Id
                INNER JOIN (
                    SELECT MIN(Id) AS MinId, TenantId, LOWER(LTRIM(RTRIM(Name))) AS NormName
                    FROM DeviceBrands
                    GROUP BY TenantId, LOWER(LTRIM(RTRIM(Name)))
                ) bm ON bm.TenantId = db.TenantId 
                     AND bm.NormName = LOWER(LTRIM(RTRIM(db.Name)));

                DELETE FROM DeviceBrands
                WHERE Id NOT IN (
                    SELECT MIN(Id)
                    FROM DeviceBrands
                    GROUP BY TenantId, LOWER(LTRIM(RTRIM(Name)))
                );
            ");

            // ADIM 2: Mükerrer modelleri temizle
            migrationBuilder.Sql(@"
                DELETE FROM DeviceModels
                WHERE Id NOT IN (
                    SELECT MIN(Id)
                    FROM DeviceModels
                    GROUP BY TenantId, BrandId, LOWER(LTRIM(RTRIM(Name)))
                );
            ");

            // ADIM 3: Unique index'leri ekle (artık güvenli)
            migrationBuilder.CreateIndex(
                name: "IX_DeviceBrands_TenantId_Name",
                table: "DeviceBrands",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeviceModels_TenantId_BrandId_Name",
                table: "DeviceModels",
                columns: new[] { "TenantId", "BrandId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeviceBrands_TenantId_Name",
                table: "DeviceBrands");

            migrationBuilder.DropIndex(
                name: "IX_DeviceModels_TenantId_BrandId_Name",
                table: "DeviceModels");
        }
    }
}

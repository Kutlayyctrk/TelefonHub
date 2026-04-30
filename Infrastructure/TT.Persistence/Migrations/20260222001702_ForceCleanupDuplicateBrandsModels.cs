using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ForceCleanupDuplicateBrandsModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ADIM 1: Tüm tenant'lardaki mükerrer markaları birleştir.
            // Önce modellerin BrandId'sini "primary" (MIN Id) olan markaya bağla.
            migrationBuilder.Sql(@"
                UPDATE dm
                SET dm.BrandId = bm.MinId
                FROM DeviceModels dm
                INNER JOIN DeviceBrands db ON dm.BrandId = db.Id
                INNER JOIN (
                    SELECT MIN(Id) AS MinId, TenantId, LOWER(LTRIM(RTRIM(Name))) AS NormName
                    FROM DeviceBrands
                    GROUP BY TenantId, LOWER(LTRIM(RTRIM(Name)))
                ) bm ON bm.TenantId = db.TenantId
                     AND bm.NormName = LOWER(LTRIM(RTRIM(db.Name)))
                WHERE db.Id != bm.MinId;
            ");

            // Sonra primary olmayan (duplicate) markaları sil.
            migrationBuilder.Sql(@"
                DELETE FROM DeviceBrands
                WHERE Id NOT IN (
                    SELECT MIN(Id)
                    FROM DeviceBrands
                    GROUP BY TenantId, LOWER(LTRIM(RTRIM(Name)))
                );
            ");

            // ADIM 2: Tüm tenant'lardaki mükerrer modelleri sil.
            migrationBuilder.Sql(@"
                DELETE FROM DeviceModels
                WHERE Id NOT IN (
                    SELECT MIN(Id)
                    FROM DeviceModels
                    GROUP BY TenantId, BrandId, LOWER(LTRIM(RTRIM(Name)))
                );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Bu migration geri alınamaz (silinen veriler geri gelmez).
        }
    }
}

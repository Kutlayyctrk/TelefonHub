using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TT.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBarcodeFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                UPDATE Devices
                SET BarcodeNumber = RIGHT('00000' + CAST(TenantId AS VARCHAR(5)), 5) + '-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 3)
                WHERE BarcodeNumber LIKE 'TT-%';

                UPDATE Accessories
                SET BarcodeNumber = RIGHT('00000' + CAST(TenantId AS VARCHAR(5)), 5) + '-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 3)
                WHERE BarcodeNumber LIKE 'TT-%';

                UPDATE Parts
                SET BarcodeNumber = RIGHT('00000' + CAST(TenantId AS VARCHAR(5)), 5) + '-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 3)
                WHERE BarcodeNumber LIKE 'TT-%';
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                UPDATE Devices
                SET BarcodeNumber = 'TT-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 6)
                WHERE BarcodeNumber NOT LIKE 'TT-%' AND BarcodeNumber LIKE '[0-9][0-9][0-9][0-9][0-9]-%';

                UPDATE Accessories
                SET BarcodeNumber = 'TT-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 6)
                WHERE BarcodeNumber NOT LIKE 'TT-%' AND BarcodeNumber LIKE '[0-9][0-9][0-9][0-9][0-9]-%';

                UPDATE Parts
                SET BarcodeNumber = 'TT-' + RIGHT(BarcodeNumber, LEN(BarcodeNumber) - 6)
                WHERE BarcodeNumber NOT LIKE 'TT-%' AND BarcodeNumber LIKE '[0-9][0-9][0-9][0-9][0-9]-%';
            ");
        }
    }
}

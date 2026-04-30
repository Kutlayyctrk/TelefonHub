using TT.Application.DTOs.Label;

namespace TT.Application.Services
{
    public interface IBarcodeService
    {
        /// <summary>
        /// Generates the next globally unique barcode number (transaction-safe).
        /// Format: TT-000000001
        /// </summary>
        Task<string> GenerateBarcodeNumberAsync();

        /// <summary>
        /// Generates a Code 128 (1D) barcode image as PNG bytes.
        /// </summary>
        byte[] GenerateCode128Image(string barcodeNumber, int width = 300, int height = 80);

        /// <summary>
        /// Generates a QR Code image as PNG bytes.
        /// </summary>
        byte[] GenerateQRCodeImage(string url, int pixelsPerModule = 10);

        /// <summary>
        /// Generates TSPL commands for a 40x30mm thermal label (Xprinter XP-429B compatible).
        /// Code 128 barcode, QR code, product name, price and tenant name.
        /// </summary>
        string GenerateTSPLCommand(LabelDataDto data, int copies = 1);

        /// <summary>
        /// Generates ESC/POS commands for a 58mm thermal receipt printer.
        /// Optimized for repair receipts: customer, device, fault, price, tenant, date.
        /// </summary>
        string GenerateEscPosCommand(LabelDataDto data);

        /// <summary>
        /// Generates TSPL commands for a 40x30mm repair receipt label (Xprinter XP-429B compatible).
        /// Compact repair info: tracking number, customer, device, fault, price.
        /// </summary>
        string GenerateRepairTSPLCommand(LabelDataDto data, int copies = 1);
    }
}

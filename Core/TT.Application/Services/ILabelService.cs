using TT.Application.DTOs.Label;
using TT.Application.Enums;

namespace TT.Application.Services
{
    public interface ILabelService
    {
        /// <summary>
        /// Generates a printable A4 PDF containing the specified quantity of barcode labels.
        /// Label size: 63.5mm x 38.1mm (21 labels per A4 page, 3 columns x 7 rows).
        /// </summary>
        byte[] GenerateLabelPdf(LabelDataDto labelData, int quantity);

        /// <summary>
        /// Generates a printable PDF for thermal printers (58mm or 80mm).
        /// Labels are rendered in a single column, one per row.
        /// </summary>
        byte[] GenerateLabelPdf(LabelDataDto labelData, int quantity, LabelFormat format);
    }
}

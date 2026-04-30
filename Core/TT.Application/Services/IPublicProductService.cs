using TT.Application.DTOs.Public;

namespace TT.Application.Services
{
    public interface IPublicProductService
    {
        /// <summary>
        /// Looks up a product by tenant slug and barcode number.
        /// Bypasses tenant query filters for public access.
        /// Returns null if tenant or product not found.
        /// Never exposes internal IDs, purchase price, profit, or stock data.
        /// </summary>
        Task<PublicProductDto?> GetProductBySlugAndBarcodeAsync(string tenantSlug, string barcodeNumber);
    }
}

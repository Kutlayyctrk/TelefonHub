namespace TT.Application.DTOs.Public
{
    public class PublicProductDto
    {
        public required string StoreName { get; set; }
        public required string ProductName { get; set; }
        public required string BarcodeNumber { get; set; }
        public decimal SalePrice { get; set; }
        public required string ProductType { get; set; }

        // Shared
        public string? BrandName { get; set; }
        public string? Category { get; set; }

        // Device-specific
        public string? Condition { get; set; }
        public bool? IsSecondHand { get; set; }
        public bool? HasInvoice { get; set; }
        public bool? HasBox { get; set; }
    }
}

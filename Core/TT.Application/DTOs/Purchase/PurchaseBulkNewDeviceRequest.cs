namespace TT.Application.DTOs.Purchase
{
    public class PurchaseBulkNewDeviceRequest
    {
        public List<PurchaseNewDeviceItemDto> Items { get; set; } = new();
        public string? Notes { get; set; }
        public bool IsDeferred { get; set; }
        public DateTime? DueDate { get; set; }
        public string Currency { get; set; } = "TL";
        public decimal? ExchangeRate { get; set; }

        // Optional Customer Information
        public int? CustomerId { get; set; }
        public bool IsNewCustomer { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerIdNumber { get; set; }
    }

    public class PurchaseNewDeviceItemDto
    {
        public int? BrandId { get; set; }
        public int? ModelId { get; set; }
        public string? IMEI { get; set; }
        public string Category { get; set; } = "Telefon";
        public string? Origin { get; set; }
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal? SalePrice { get; set; }
        public bool HasWarranty { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
    }
}

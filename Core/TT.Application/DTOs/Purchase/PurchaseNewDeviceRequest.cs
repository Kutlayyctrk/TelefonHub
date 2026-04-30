namespace TT.Application.DTOs.Purchase
{
    public class PurchaseNewDeviceRequest
    {
        public int? BrandId { get; set; }
        public int? ModelId { get; set; }
        public string? IMEI { get; set; } // Opsiyonel
        public string Category { get; set; } = "Telefon"; // Telefon, Tablet, Laptop
        public string? Origin { get; set; } // TR, Yurtdışı
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal? SalePrice { get; set; }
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
        public string? CustomerIdNumber { get; set; }
    }
}

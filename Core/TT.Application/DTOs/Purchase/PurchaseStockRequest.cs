namespace TT.Application.DTOs.Purchase
{
    public class PurchaseStockRequest
    {
        public int? SupplierId { get; set; }
        public string? ItemType { get; set; }
        public string? InvoiceNumber { get; set; }
        public string? Notes { get; set; }
        public int[]? ItemIds { get; set; }
        public int[]? Quantities { get; set; }
        public decimal[]? UnitCosts { get; set; }
        public decimal[]? SalePrices { get; set; }
        public string[]? ItemTypes { get; set; }
        public int[]? DeviceBrandIds { get; set; }
        public int[]? DeviceModelIds { get; set; }
        public string[]? DeviceCategories { get; set; }
        public string[]? DeviceCustomModelNames { get; set; }
        public int[]? DeviceQuantities { get; set; }
        public decimal[]? DeviceUnitCosts { get; set; }
        public string[]? DeviceStorages { get; set; }
        public bool IsDeferred { get; set; }
        public DateTime? DueDate { get; set; }
        public string Currency { get; set; } = "TL";
        public decimal? ExchangeRate { get; set; }
    }
}

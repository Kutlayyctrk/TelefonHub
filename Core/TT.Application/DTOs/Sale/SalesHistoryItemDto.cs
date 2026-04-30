namespace TT.Application.DTOs.Sale
{
    public class SalesHistoryItemDto
    {
        public int Id { get; set; }
        public DateTime SoldDate { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string? IMEI { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal SalePrice { get; set; }
        public decimal TotalCost { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal TotalProfit { get; set; } // Eklenen alan
        public string? BuyerName { get; set; }
        public string? BuyerPhone { get; set; }
        public bool IsAccessory { get; set; }
        public int Quantity { get; set; } = 1;

        // Sale-level fields for grouped display
        public int? SaleId { get; set; }
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public bool IsCancelled { get; set; }
        public bool IsCancellationPending { get; set; }
        public string? CancellationReason { get; set; }
        public string? PaymentType { get; set; }
    }
}

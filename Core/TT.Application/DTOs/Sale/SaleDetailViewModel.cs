namespace TT.Application.DTOs.Sale
{
    public class SaleDetailViewModel
    {
        public int SaleId { get; set; }
        public DateTime SaleDate { get; set; }
        public string SaleType { get; set; } = string.Empty;
        public string? PaymentType { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal SubTotal { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal GrandTotal { get; set; }
        public string? AssignedStaffName { get; set; }
        public bool IsCancelled { get; set; }
        public bool IsCancellationPending { get; set; }
        public string? CancellationReason { get; set; }
        public List<SaleDetailItemDto> Items { get; set; } = [];
    }

    public class SaleDetailItemDto
    {
        public int SaleItemId { get; set; }
        public string ItemType { get; set; } = string.Empty;
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalPrice { get; set; }
        public bool? IsSecondHand { get; set; }
        public string? Imei { get; set; }
        public string? Color { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal Profit => TotalPrice - (UnitCost * Quantity) - VatAmount - CommissionAmount;
    }
}

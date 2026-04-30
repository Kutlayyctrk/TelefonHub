namespace TT.Application.DTOs.Repair
{
    public class RepairHistoryItemDto
    {
        public int Id { get; set; }
        public DateTime CompletedDate { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public decimal TotalRevenue { get; set; } // Kâr + Maliyet + KDV + Komisyon
        public decimal TotalCost { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public int WarrantyDays { get; set; }
        public TT.Domain.Enums.PaymentStatus PaymentStatus { get; set; }
    }
}

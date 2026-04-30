namespace TT.UI.Models
{
    public class DeviceSaleItem
    {
        public string BrandName { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string IMEI { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal AdditionalCost { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal TotalCost => PurchasePrice + AdditionalCost;
        public decimal TotalRevenue => SalePrice;
        public decimal Profit => SalePrice - TotalCost - VatAmount - CommissionAmount;
        public bool IsSecondHand { get; set; }
        public DateTime? SoldDate { get; set; }
    }
}

namespace TT.UI.Models
{
    public class AccessorySaleItem
    {
        public int AccessoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public decimal UnitPurchasePrice { get; set; }
        public decimal UnitSalePrice { get; set; }
        public decimal TotalPurchasePrice => QuantitySold * UnitPurchasePrice;
        public decimal TotalSalePrice => QuantitySold * UnitSalePrice;
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal Profit => TotalSalePrice - TotalPurchasePrice - VatAmount - CommissionAmount;
    }
}

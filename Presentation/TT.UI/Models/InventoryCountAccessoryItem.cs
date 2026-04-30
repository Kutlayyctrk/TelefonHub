namespace TT.UI.Models
{
    public class InventoryCountAccessoryItem
    {
        public int AccessoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? BarcodeNumber { get; set; }
        public int SystemQuantity { get; set; }
        public int CountedQuantity { get; set; }
        public int Difference => CountedQuantity - SystemQuantity;
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal DifferenceCostImpact => Difference * PurchasePrice;
        public decimal DifferenceSaleImpact => Difference * SalePrice;
    }
}

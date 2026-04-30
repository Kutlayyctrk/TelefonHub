namespace TT.UI.Models
{
    public class InventoryCountDeviceItem
    {
        public int DeviceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? IMEI { get; set; }
        public int SystemQuantity { get; set; } = 1;
        public int CountedQuantity { get; set; }
        public int Difference => CountedQuantity - SystemQuantity;
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal DifferenceCostImpact => Difference * PurchasePrice;
        public decimal DifferenceSaleImpact => Difference * SalePrice;
    }
}

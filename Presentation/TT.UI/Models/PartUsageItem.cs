namespace TT.UI.Models
{
    public class PartUsageItem
    {
        public string PartName { get; set; } = string.Empty;
        public int RepairId { get; set; }
        public int QuantityUsed { get; set; }
        public decimal UnitPurchasePrice { get; set; }
        public decimal TotalPurchasePrice => QuantityUsed * UnitPurchasePrice;
    }
}

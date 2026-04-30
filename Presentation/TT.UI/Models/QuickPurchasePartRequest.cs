namespace TT.UI.Models
{
    public class QuickPurchasePartRequest
    {
        public int PartId { get; set; }
        public int Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public int? SupplierId { get; set; }
    }
}

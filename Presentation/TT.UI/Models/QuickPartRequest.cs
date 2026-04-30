namespace TT.UI.Models
{
    public class QuickPartRequest
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public int? SupplierId { get; set; }
    }
}

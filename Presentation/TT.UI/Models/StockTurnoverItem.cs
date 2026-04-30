namespace TT.UI.Models
{
    public class StockTurnoverItem
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public int AverageStock { get; set; }
        public decimal TurnoverRate => AverageStock > 0 ? (decimal)QuantitySold / AverageStock : 0;
    }
}

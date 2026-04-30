namespace TT.UI.Models
{
    public class EfficiencyProductItem
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // Tamir / Aksesuar / Cihaz
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit => Revenue - Cost;
    }
}

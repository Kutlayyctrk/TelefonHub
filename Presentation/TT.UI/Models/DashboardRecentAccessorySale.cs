namespace TT.UI.Models
{
    public class DashboardRecentAccessorySale
    {
        public int Id { get; set; }
        public string AccessoryName { get; set; } = string.Empty;
        public int TotalSoldQuantity { get; set; }
        public decimal SalePrice { get; set; }
        public DateTime? LastSoldDate { get; set; }
    }
}

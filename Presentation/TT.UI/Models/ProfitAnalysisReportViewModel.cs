namespace TT.UI.Models
{
    public class ProfitAnalysisReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // En Çok Kâr Eden Ürünler (Top 5)
        public List<EfficiencyProductItem> TopProfitProducts { get; set; } = [];

        // Kategori Bazlı Kâr
        public List<CategoryProfitItem> CategoryBreakdown { get; set; } = [];

        // Full product list for accurate summary metrics (set by controller)
        public List<EfficiencyProductItem> AllProducts { get; set; } = [];

        // Giderler & Kesintiler (Sales raporuyla aynı formül)
        public decimal TotalExpenses { get; set; }
        public decimal TotalVatAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }

        // Brüt Kâr = Gelir - Maliyet
        public decimal GrossProfit => AllProducts.Sum(x => x.Profit);

        // Net Kâr = Brüt Kâr - İşletme Giderleri - KDV - Komisyon
        public decimal TotalProfit => GrossProfit - TotalExpenses - TotalVatAmount - TotalCommissionAmount;

        public int TotalItemsSold => AllProducts.Sum(x => x.QuantitySold);
        public string BestCategory
        {
            get
            {
                if (AllProducts.Count == 0) return "-";
                return AllProducts
                    .GroupBy(x => x.Category)
                    .OrderByDescending(g => g.Sum(x => x.Profit))
                    .First().Key;
            }
        }
        public decimal AverageProfitPerItem
        {
            get
            {
                int total = TotalItemsSold;
                return total > 0 ? TotalProfit / total : 0;
            }
        }

        public bool HasData =>
            AllProducts.Count > 0;
    }

    public class CategoryProfitItem
    {
        public string Category { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit => Revenue - Cost;
        public decimal Margin => Revenue > 0 ? (Profit / Revenue * 100) : 0;
    }
}

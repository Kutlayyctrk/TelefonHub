namespace TT.UI.Models
{
    public class EfficiencyReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // 1. En Çok Kâr Ettiren Ürünler (Top 5)
        public List<EfficiencyProductItem> TopProfitProducts { get; set; } = [];

        // 2. En Az Kâr Ettiren Ürünler (Bottom 5)
        public List<EfficiencyProductItem> BottomProfitProducts { get; set; } = [];

        // 3. En Çok Satılanlar (Top 5 by Volume)
        public List<EfficiencyProductItem> TopSellingProducts { get; set; } = [];

        // 4. En Az Satılanlar (Bottom 5 by Volume)
        public List<EfficiencyProductItem> BottomSellingProducts { get; set; } = [];

        // 5. Stok Hızı Analizi (Top 5 fastest turnover)
        public List<StockTurnoverItem> StockTurnoverProducts { get; set; } = [];

        // Summary metrics
        public decimal TotalProfit => AllProducts.Sum(x => x.Profit);
        public int TotalItemsSold => AllProducts.Sum(x => x.QuantitySold);
        public string BestCategory
        {
            get
            {
                if (!AllProducts.Any()) return "-";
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
            TopProfitProducts.Count > 0 ||
            BottomProfitProducts.Count > 0 ||
            TopSellingProducts.Count > 0 ||
            BottomSellingProducts.Count > 0 ||
            StockTurnoverProducts.Count > 0;

        private List<EfficiencyProductItem>? _allProducts;
        private List<EfficiencyProductItem> AllProducts
        {
            get
            {
                if (_allProducts != null) return _allProducts;
                var seen = new HashSet<(string Name, string Category)>();
                var result = new List<EfficiencyProductItem>();
                foreach (var list in new[] { TopProfitProducts, BottomProfitProducts, TopSellingProducts, BottomSellingProducts })
                {
                    foreach (var item in list)
                    {
                        if (seen.Add((item.Name, item.Category)))
                            result.Add(item);
                    }
                }
                _allProducts = result;
                return _allProducts;
            }
        }
    }
}

namespace TT.UI.Models
{
    public class StockTurnoverReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Top turnover products for table display (Top 5)
        public List<StockTurnoverItem> StockTurnoverProducts { get; set; } = [];

        // Full turnover list for accurate summary metrics (set by controller)
        public List<StockTurnoverItem> AllTurnoverProducts { get; set; } = [];

        // Summary metrics (computed from full list)
        public decimal AverageTurnoverRate => AllTurnoverProducts.Count > 0
            ? AllTurnoverProducts.Average(x => x.TurnoverRate)
            : 0;
        public int FastMovingCount => AllTurnoverProducts.Count(x => x.TurnoverRate >= 1);
        public int SlowMovingCount => AllTurnoverProducts.Count(x => x.TurnoverRate < 1);
        public int TotalTrackedProducts => AllTurnoverProducts.Count;

        public bool HasData => StockTurnoverProducts.Count > 0;
    }
}

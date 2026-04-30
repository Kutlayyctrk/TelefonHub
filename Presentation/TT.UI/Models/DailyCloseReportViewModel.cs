using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class DailyCloseReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public List<DailyCloseSummaryItem> DailyRecords { get; set; } = [];

        // Monthly summary metrics
        public decimal TotalProfitThisMonth => DailyRecords.Sum(x => x.NetProfit);
        public DateTime? BestDayThisMonth => DailyRecords.Count > 0
            ? DailyRecords.OrderByDescending(x => x.NetProfit).First().Date
            : null;
        public decimal BestDayProfit => DailyRecords.Count > 0
            ? DailyRecords.Max(x => x.NetProfit)
            : 0;
        public decimal AverageDailyProfit => DailyRecords.Count > 0
            ? TotalProfitThisMonth / DailyRecords.Count
            : 0;
        public int TotalCompletedRepairsThisMonth => DailyRecords.Sum(x => x.CompletedRepairsCount);

        public bool HasData => DailyRecords.Count > 0;
    }
}

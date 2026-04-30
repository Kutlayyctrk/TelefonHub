using TT.Domain.Enums;
using TT.UI.Helpers;

namespace TT.UI.Models
{
    public class ExpenseReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public List<ExpenseReportItem> Expenses { get; set; } = [];

        // Metric Cards
        public decimal TotalExpenses => Expenses.Sum(x => x.Amount);
        public decimal MonthlyAverage
        {
            get
            {
                if (!Expenses.Any()) return 0;
                int months = Math.Max(1, (int)Math.Ceiling((EndDate - StartDate).TotalDays / 30.0));
                return TotalExpenses / months;
            }
        }
        public int RecurringCount => Expenses.Count(x => x.IsRecurring);
        public string HighestCategoryName
        {
            get
            {
                if (!Expenses.Any()) return "-";
                var top = Expenses
                    .GroupBy(x => x.CategoryDisplayName)
                    .OrderByDescending(g => g.Sum(x => x.Amount))
                    .First();
                return top.Key;
            }
        }
        public decimal HighestCategoryAmount
        {
            get
            {
                if (!Expenses.Any()) return 0;
                return Expenses
                    .GroupBy(x => x.CategoryDisplayName)
                    .OrderByDescending(g => g.Sum(x => x.Amount))
                    .First()
                    .Sum(x => x.Amount);
            }
        }

        // Chart Data
        public Dictionary<string, decimal> CategoryBreakdown =>
            Expenses
                .GroupBy(x => x.CategoryDisplayName)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        public Dictionary<string, decimal> MonthlyTrend =>
            Expenses
                .GroupBy(x => x.ExpenseDate.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        public Dictionary<string, decimal> PeriodBreakdown =>
            Expenses
                .GroupBy(x => x.PeriodDisplayName)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        public bool HasData => Expenses.Count > 0;
    }
}

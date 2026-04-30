namespace TT.UI.Models
{
    public class SubscriptionPlanViewModel
    {
        public int PlanType { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal YearlyPrice { get; set; }
        public int DurationMonths { get; set; }
        public List<string> Features { get; set; } = new();
        public bool IsPopular { get; set; }

        public decimal MonthlyCostIfYearly => Math.Round(YearlyPrice / 12, 0);
        public decimal YearlySavings => (Price * 12) - YearlyPrice;
        public int YearlyDiscountPercent => Price > 0 ? (int)Math.Round(YearlySavings / (Price * 12) * 100) : 0;
    }
}

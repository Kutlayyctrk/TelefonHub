using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class RepairCompletionReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public List<RepairCompletionItem> CompletedRepairs { get; set; } = [];

        public int TotalCompletedCount => CompletedRepairs.Count;
        public decimal TotalRevenue => CompletedRepairs.Sum(x => x.Revenue);
        public decimal TotalCost => CompletedRepairs.Sum(x => x.TotalCost);
        public decimal TotalProfit => CompletedRepairs.Sum(x => x.TotalProfit);
        public decimal TotalPartCost => CompletedRepairs.Sum(x => x.PartCost);
        public decimal TotalVatAmount => CompletedRepairs.Sum(x => x.VatAmount);
        public decimal TotalCommissionAmount => CompletedRepairs.Sum(x => x.CommissionAmount);

        public bool HasData => CompletedRepairs.Count > 0;
    }
}

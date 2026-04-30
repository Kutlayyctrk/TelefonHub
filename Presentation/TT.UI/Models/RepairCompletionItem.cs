using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class RepairCompletionItem
    {
        public int RepairId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? DeviceBrandName { get; set; }
        public string? DeviceModelName { get; set; }
        public string FaultDescription { get; set; } = string.Empty;
        public decimal EstimatedPrice { get; set; }
        public decimal Revenue { get; set; }
        public decimal PartCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalProfit { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public RepairStatus RepairStatus { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
    }
}

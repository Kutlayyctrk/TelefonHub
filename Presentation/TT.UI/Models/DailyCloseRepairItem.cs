using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class DailyCloseRepairItem
    {
        public int RepairId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? DeviceBrandName { get; set; }
        public string? DeviceModelName { get; set; }
        public string FaultDescription { get; set; } = string.Empty;
        public decimal RepairPrice { get; set; }
        public decimal PartCost { get; set; }
        public decimal TotalProfit => RepairPrice - PartCost;
        public RepairStatus RepairStatus { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
    }
}

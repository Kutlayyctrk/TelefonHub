using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class DashboardRecentRepair
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? DeviceBrandName { get; set; }
        public string? DeviceModelName { get; set; }
        public string FaultDescription { get; set; } = string.Empty;
        public RepairStatus RepairStatus { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}

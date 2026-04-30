using TT.Domain.Enums;

namespace TT.Application.DTOs.Public
{
    public class PublicRepairTrackingDto
    {
        public string TrackingNumber { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyPhone { get; set; } = string.Empty;
        public string? DeviceBrand { get; set; }
        public string? DeviceModel { get; set; }
        public string FaultDescription { get; set; } = string.Empty;
        public RepairStatus RepairStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime DeliveryDeadline { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
    }
}

using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Repair
{
    public class RepairReadDto : BaseDto
    {
        public int Id { get; set; }
        public string? RepairTrackingNumber { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public RepairType RepairType { get; set; }
        public int? DeviceBrandId { get; set; }
        public string? DeviceBrandName { get; set; }
        public int? DeviceModelId { get; set; }
        public string? DeviceModelName { get; set; }
        public string? DeviceColor { get; set; }
        public string? IMEI { get; set; }
        public string FaultDescription { get; set; }
        public string? DevicePassword { get; set; }
        public string? FrontPhotoUrl { get; set; }
        public string? BackPhotoUrl { get; set; }
        public decimal? EstimatedPrice { get; set; }
        public decimal RepairPrice { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalProfit { get; set; }
        public RepairStatus RepairStatus { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public string? TechnicianNotes { get; set; }
        public string? CancellationReason { get; set; }
        public DateTime DeliveryDeadline { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public DateTime? PaymentDate { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public int WarrantyDays { get; set; }
        public bool IsDelivered => RepairStatus == RepairStatus.Delivered;
    }
}

using TT.Domain.Enums;

namespace TT.Application.DTOs.Waste
{
    public class WasteRecordReadDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string ItemType { get; set; } = string.Empty;
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }
        public string? Reason { get; set; }
        public WasteStatus WasteStatus { get; set; }
        public int CreatedByUserId { get; set; }
        public string? CreatedByUserName { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string? ApprovedByUserName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionNote { get; set; }
        public int? ExpenseId { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}

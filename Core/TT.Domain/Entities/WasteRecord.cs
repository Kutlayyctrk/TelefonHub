using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class WasteRecord : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }

        // Kay�p kalemi t�r�: "Accessory" veya "SparePart"
        public string ItemType { get; set; } = string.Empty;
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;

        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }

        public string? Reason { get; set; }
        public WasteStatus WasteStatus { get; set; }

        public int CreatedByUserId { get; set; }
        public int? ApprovedByUserId { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionNote { get; set; }

        // Onayland���nda olu�turulan gider kayd�
        public int? ExpenseId { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser CreatedByUser { get; set; } = null!;
        public virtual ApplicationUser? ApprovedByUser { get; set; }
        public virtual Expense? Expense { get; set; }
    }
}

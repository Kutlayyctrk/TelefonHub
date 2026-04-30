using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Purchase : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int? SupplierId { get; set; }
        public int? CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }
        public string PurchaseType { get; set; } // "Cihaz", "Aksesuar", "YedekParca", "Stok"
        public string? InvoiceNumber { get; set; }
        public string? Notes { get; set; }
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalAmount { get; set; }

        // Deferred Payment (Vadeli Alım)
        public bool IsDeferred { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsPaid { get; set; }

        public string Currency { get; set; } = "TL"; // "TL" or "USD"
        public decimal? ExchangeRate { get; set; }

        // Cancellation
        public bool IsCancelled { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancellationReason { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Supplier? Supplier { get; set; }
        public virtual ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
    }
}

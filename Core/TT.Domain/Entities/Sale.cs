using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Sale : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string SaleType { get; set; } = "Cihaz"; // "Cihaz", "Aksesuar", "Karma"
        public string? PaymentType { get; set; } // "Nakit", "KrediKarti", "Havale"
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal SubTotal { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal GrandTotal { get; set; }
        public bool IsCancelled { get; set; }
        public bool IsCancellationPending { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancellationReason { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Customer? Customer { get; set; }
        public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    }
}

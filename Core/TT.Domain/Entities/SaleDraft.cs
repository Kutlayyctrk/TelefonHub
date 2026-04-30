using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    /// <summary>
    /// Satýþ Personeli tarafýndan oluþturulan, kasiyerin tamamlamasý için bekleyen taslak satýþ.
    /// Öðeler JSON olarak saklanýr; gerçek stok hareketi veya finansal kayýt içermez.
    /// </summary>
    public class SaleDraft : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }

        /// <summary>
        /// Zorunlu müþteri adý (Satýþ Personeli tarafýndan girilir).
        /// </summary>
        public string CustomerName { get; set; } = string.Empty;

        /// <summary>
        /// JSON dizisi — her öðe: { itemType, itemId, itemName, quantity, salePrice }
        /// </summary>
        public string ItemsJson { get; set; } = "[]";

        /// <summary>
        /// Sepet kalemlerinin toplam sayýsý (hýzlý liste görünümü için).
        /// </summary>
        public int ItemCount { get; set; }

        /// <summary>
        /// Hesaplanan tahmini toplam (bilgi amaçlý, baðlayýcý deðil).
        /// </summary>
        public decimal EstimatedTotal { get; set; }

        public SaleDraftStatus DraftStatus { get; set; } = SaleDraftStatus.Bekliyor;

        public int CreatedByUserId { get; set; }
        public int? CompletedByUserId { get; set; }
        public DateTime? CompletedAt { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser CreatedByUser { get; set; } = null!;
        public virtual ApplicationUser? CompletedByUser { get; set; }
    }
}

using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class MarketListing : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int DeviceId { get; set; }

        // Bayi fiyatý (diðer kullanýcýlarýn göreceði fiyat)
        public decimal DealerPrice { get; set; }

        // Konum (Tenant'tan kopyalanýr)
        public string City { get; set; } = default!;
        public string? District { get; set; }

        // Satýcý iletiþim bilgileri
        public string ContactName { get; set; } = default!;
        public string ContactPhone { get; set; } = default!;
        public string? ContactEmail { get; set; }

        // Ýlan açýklamasý
        public string? Description { get; set; }

        // Ýlan durumu
        public bool IsActive { get; set; } = true;

        // Cihaz satýldýysa markette "Satýldý" olarak gösterilir, 24 saat sonra kaldýrýlýr
        public bool IsSold { get; set; }
        public DateTime? SoldAt { get; set; }

        // Görüntülenme sayacý
        public int ViewCount { get; set; }

        // Denormalize cihaz bilgileri (cross-tenant arama için)
        public string BrandName { get; set; } = default!;
        public string ModelName { get; set; } = default!;
        public string? Storage { get; set; }
        public string? Color { get; set; }
        public int? BatteryPercentage { get; set; }
        public string? Condition { get; set; }
        public string? Category { get; set; }
        public bool IsSecondHand { get; set; }
        public string? Photo1Url { get; set; }
        public string? Photo2Url { get; set; }
        public string? Origin { get; set; }
        public bool HasWarranty { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        // Ýlaný oluþturan kullanýcý
        public int CreatedByUserId { get; set; }

        // Navigation properties
        public virtual Tenant Tenant { get; set; } = default!;
        public virtual Device Device { get; set; } = default!;
        public virtual ApplicationUser CreatedByUser { get; set; } = default!;
    }
}

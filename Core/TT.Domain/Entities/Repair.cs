using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class Repair : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int CustomerId { get; set; }

        public string? RepairTrackingNumber { get; set; } // Unique tracking number (e.g., T-00001-000000001)

        public RepairType RepairType { get; set; } // Tamir türü
        public int? DeviceBrandId { get; set; } // Cihaz markası (varsa)
        public int? DeviceModelId { get; set; } // Cihaz modeli (varsa)
        public string? DeviceColor { get; set; } // Cihazın rengi (varsa)
        public string? IMEI { get; set; } // Cihaz IMEI (Varsa)
        public string FaultDescription { get; set; } // Cihazdaki arıza veya sorunların detaylı açıklaması
        public string? DevicePassword { get; set; } // Cihazın şifresi (varsa)
        public string? FrontPhotoUrl { get; set; } // Cihazın ön fotoğrafı (varsa)
        public string? BackPhotoUrl { get; set; } // Cihazın arka fotoğrafı (varsa)

        // Fiyat Bilgileri
        public decimal? EstimatedPrice { get; set; } // Müşteriye verilen tahmini fiyat
        public decimal RepairPrice { get; set; } // Müşteriden alınan toplam tamir ücreti (parça + işçilik)
        public decimal TotalCost { get; set; } // Parça alış maliyeti toplamı
        public decimal TotalProfit { get; set; } // Toplam kar (RepairPrice - TotalCost)

        // KDV & Komisyon
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }

        // Durum
        public RepairStatus RepairStatus { get; set; } 
        public PaymentStatus PaymentStatus { get; set; }
        public string? TechnicianNotes { get; set; } // Teknisyenin ek notları, yapılan işlemler vs.
        public string? CancellationReason { get; set; } // İptal nedeni

        // Süre Takibi
        public DateTime DeliveryDeadline { get; set; } // Teslim bitiş zamanı

        // Tarihler
        public DateTime? CompletedDate { get; set; } // Tamamlanma tarihi
        public DateTime? DeliveredDate { get; set; } // Müşteriye teslim tarihi
        public DateTime? PaymentDate { get; set; } // Ödeme tarihi (gelir tanıma tarihi)

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual Customer Customer { get; set; }
        public virtual DeviceBrand DeviceBrand { get; set; }
        public virtual DeviceModel DeviceModel { get; set; }
        public virtual ICollection<RepairItem> RepairItems { get; set; }
    }
}
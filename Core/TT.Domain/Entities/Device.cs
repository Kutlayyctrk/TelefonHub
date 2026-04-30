using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Device : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int? BrandId { get; set; }
        public int? ModelId { get; set; }
        public string? IMEI { get; set; }
        public string? Condition { get; set; } // "A+", "A", "B", "C"
        public string? Category { get; set; } // "Telefon", "Tablet", "Laptop"
        public string? CustomModelName { get; set; }
        public decimal PurchasePrice { get; set; } // Alış
        public decimal SalePrice { get; set; } // Satış
        public bool IsSold { get; set; } // Satıldı mı?
        public bool IsSecondHand { get; set; } = true; // true = 2. El, false = Sıfır
        public string? Origin { get; set; } // "TR" veya "Yurtdışı"
        public DateTime? SoldDate { get; set; }

        // Alıcı Bilgileri
        public string? BuyerName { get; set; }
        public string? BuyerPhone { get; set; }

        // Satıcı Bilgileri
        public int? SellerId { get; set; }
        public virtual Customer? Seller { get; set; }
        public string? SellerName { get; set; }
        public string? SellerPhone { get; set; }
        public string? SellerIdNumber { get; set; }
        public string? SellerAddress { get; set; }

        // Kimlik Fotoğrafları (Tutanak için)
        public string? IdentityFrontPhotoUrl { get; set; }
        public string? IdentityBackPhotoUrl { get; set; }

        // 2. El Alım Detayları
        public bool HasInvoice { get; set; }
        public string? Storage { get; set; } // "64GB", "128GB", "256GB", "512GB", "1TB"
        public int? BatteryPercentage { get; set; }
        public bool HasBox { get; set; }
        public string? DevicePhoto1Url { get; set; }
        public string? DevicePhoto2Url { get; set; }

        // Garanti Bilgisi
        public bool HasWarranty { get; set; }
        public DateTime? WarrantyEndDate { get; set; }

        // Barcode
        public string? BarcodeNumber { get; set; }

        // Payment & Tax
        public string? PaymentType { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public string? Color { get; set; }
        public decimal CommissionAmount { get; set; }

        // Ek Maliyet (Additional Cost)
        public decimal AdditionalCost { get; set; }

        // Notlar (Device Notes)
        public string? Notes { get; set; }

        // Purchase relation
        public int? PurchaseId { get; set; }
        public virtual Purchase? Purchase { get; set; }

        public virtual Tenant Tenant { get; set; }
        public virtual DeviceBrand Brand { get; set; }
        public virtual DeviceModel Model { get; set; }
    }
}

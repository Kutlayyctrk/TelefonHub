using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Device
{
    public class DeviceUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Display(Name = "Marka")]
        public int? BrandId { get; set; }

        [Display(Name = "Model")]
        public int? ModelId { get; set; }

        [Display(Name = "IMEI Numarası")]
        public string? IMEI { get; set; }

        [Display(Name = "Durum")]
        public string? Condition { get; set; }

        [Display(Name = "Kategori")]
        public string? Category { get; set; }

        [Display(Name = "Renk")]
        public string? Color { get; set; }

        [Display(Name = "Özel Model Adı")]
        public string? CustomModelName { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Alış Fiyatı")]
        public decimal PurchasePrice { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Satış Fiyatı")]
        public decimal SalePrice { get; set; }

        [Display(Name = "Satıldı mı?")]
        public bool IsSold { get; set; }

        [Display(Name = "Satış Tarihi")]
        public DateTime? SoldDate { get; set; }

        [Display(Name = "Alıcı Adı")]
        public string? BuyerName { get; set; }

        [Display(Name = "Alıcı Telefon")]
        public string? BuyerPhone { get; set; }

        [Display(Name = "İkinci El mi?")]
        public bool IsSecondHand { get; set; }

        [Display(Name = "Menşei")]
        public string? Origin { get; set; }

        [Display(Name = "Satıcı Adı")]
        public string? SellerName { get; set; }

        [Display(Name = "Satıcı Adresi")]
        public string? SellerAddress { get; set; }

        [Display(Name = "Kimlik Ön Yüz Fotoğrafı")]
        public string? IdentityFrontPhotoUrl { get; set; }

        [Display(Name = "Kimlik Arka Yüz Fotoğrafı")]
        public string? IdentityBackPhotoUrl { get; set; }

        [Display(Name = "Fatura Var mı?")]
        public bool HasInvoice { get; set; }

        [Display(Name = "Depolama")]
        public string? Storage { get; set; }

        [Display(Name = "Pil Yüzdesi")]
        [Range(1, 100, ErrorMessage = "Pil yüzdesi 1 ile 100 arasında olmalıdır.")]
        public int? BatteryPercentage { get; set; }

        [Display(Name = "Kutusu Var mı?")]
        public bool HasBox { get; set; }

        [Display(Name = "Garanti Var mı?")]
        public bool HasWarranty { get; set; }

        [Display(Name = "Garanti Bitiş Tarihi")]
        public DateTime? WarrantyEndDate { get; set; }

        [Display(Name = "Cihaz Fotoğrafı 1")]
        public string? DevicePhoto1Url { get; set; }

        [Display(Name = "Cihaz Fotoğrafı 2")]
        public string? DevicePhoto2Url { get; set; }

        [Display(Name = "Barkod Numarası")]
        public string? BarcodeNumber { get; set; }

        public string? PaymentType { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }

        [Display(Name = "Ek Maliyet")]
        public decimal AdditionalCost { get; set; }

        [Display(Name = "Notlar")]
        public string? Notes { get; set; }
    }
}

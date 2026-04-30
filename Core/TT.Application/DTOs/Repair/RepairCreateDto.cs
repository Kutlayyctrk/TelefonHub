using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Repair
{
    public class RepairCreateDto : BaseDto
    {
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Müşteri")]
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Tamir Tipi")]
        public RepairType RepairType { get; set; }

        [Display(Name = "Cihaz Markası")]
        public int? DeviceBrandId { get; set; }

        [Display(Name = "Cihaz Modeli")]
        public int? DeviceModelId { get; set; }

        [Display(Name = "Cihaz Rengi")]
        public string? DeviceColor { get; set; }

        [Display(Name = "Cihaz IMEI Numarası")]
        public string? IMEI { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Arıza Açıklaması")]
        public string FaultDescription { get; set; }

        [Display(Name = "Cihaz Şifresi")]
        public string? DevicePassword { get; set; }

        [Display(Name = "Ön Fotoğraf")]
        public string? FrontPhotoUrl { get; set; }

        [Display(Name = "Arka Fotoğraf")]
        public string? BackPhotoUrl { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Teslim Mühleti")]
        public DateTime DeliveryDeadline { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Tamir Ücreti 0'dan büyük veya eşit olmalıdır.")]
        [Display(Name = "Tamir Ücreti")]
        public decimal RepairPrice { get; set; }
    }
}

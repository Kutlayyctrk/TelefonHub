using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Supplier
{
    public class SupplierUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Firma Adı")]
        public string CompanyName { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "İletişim Kişisi")]
        public string? ContactPerson { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Display(Name = "Adres")]
        public string? Address { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Tedarikçi Tipi")]
        public SupplierType SupplierType { get; set; }

        [Display(Name = "Notlar")]
        public string? Notes { get; set; }
    }
}

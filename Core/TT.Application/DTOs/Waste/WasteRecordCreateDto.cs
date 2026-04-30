using System.ComponentModel.DataAnnotations;

namespace TT.Application.DTOs.Waste
{
    public class WasteRecordCreateDto
    {
        [Required(ErrorMessage = "{0} alaný zorunludur.")]
        [Display(Name = "Kalem Türü")]
        public string ItemType { get; set; } = string.Empty; // "Accessory" veya "SparePart"

        [Required(ErrorMessage = "{0} alaný zorunludur.")]
        [Display(Name = "Kalem")]
        public int ItemId { get; set; }

        [Required(ErrorMessage = "{0} alaný zorunludur.")]
        [Range(1, int.MaxValue, ErrorMessage = "{0} en az 1 olmalýdýr.")]
        [Display(Name = "Miktar")]
        public int Quantity { get; set; }

        [Display(Name = "Neden")]
        [MaxLength(500)]
        public string? Reason { get; set; }
    }
}

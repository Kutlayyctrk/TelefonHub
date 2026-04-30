using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Part
{
    public class PartUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Kategori")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Parça Adı")]
        public string Name { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Stok Adedi")]
        public int StockQuantity { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Alış Fiyatı")]
        public decimal PurchasePrice { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Minimum Stok Seviyesi")]
        public int MinStockLevel { get; set; }

        [Display(Name = "Barkod Numarası")]
        public string? BarcodeNumber { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.PartCategory
{
    public class PartCategoryUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Kategori Adı")]
        public string Name { get; set; }
    }
}

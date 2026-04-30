using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceBrand
{
    public class DeviceBrandCreateDto : BaseDto
    {
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Marka Adı")]
        public string Name { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceModel
{
    public class DeviceModelCreateDto : BaseDto
    {
        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Marka")]
        public int BrandId { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Model Adı")]
        public string Name { get; set; }
    }
}

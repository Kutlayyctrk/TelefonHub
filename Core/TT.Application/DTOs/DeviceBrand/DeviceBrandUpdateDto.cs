using System.ComponentModel.DataAnnotations;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceBrand
{
    public class DeviceBrandUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} alanı zorunludur.")]
        [Display(Name = "Marka Adı")]
        public string Name { get; set; }
    }
}

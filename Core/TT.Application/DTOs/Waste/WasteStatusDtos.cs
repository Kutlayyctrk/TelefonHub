using System.ComponentModel.DataAnnotations;

namespace TT.Application.DTOs.Waste
{
    public class WasteApproveDto
    {
        [Required]
        public int Id { get; set; }
    }

    public class WasteRejectDto
    {
        [Required]
        public int Id { get; set; }

        [MaxLength(500)]
        [Display(Name = "Red Notu")]
        public string? RejectionNote { get; set; }
    }
}

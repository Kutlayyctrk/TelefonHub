using System.ComponentModel.DataAnnotations;

namespace TT.UI.Models
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string Email { get; set; } = "";

        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        public string? ConfirmNewPassword { get; set; }

        // Read-only subscription info for Yönetici
        public string? PlanName { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }

        // Ýþletme bilgileri (Yönetici only)
        public bool IsYonetici { get; set; }
        public string? CompanyName { get; set; }
        public string? CompanyAddress { get; set; }
    }
}

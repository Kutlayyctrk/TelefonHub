using System.ComponentModel.DataAnnotations;

namespace TT.UI.Models
{
    public class AddStaffViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Ge\u00e7erli bir e-posta adresi giriniz.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "\u015eifre zorunludur.")]
        [MinLength(6, ErrorMessage = "\u015eifre en az 6 karakter olmal\u0131d\u0131r.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "En az bir rol se\u00e7ilmelidir.")]
        public List<int> SelectedRoles { get; set; } = new();
    }
}

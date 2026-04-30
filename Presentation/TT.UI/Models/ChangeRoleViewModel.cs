using System.ComponentModel.DataAnnotations;

namespace TT.UI.Models
{
    public class ChangeRoleViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "En az bir rol se\u00e7ilmelidir.")]
        public List<int> SelectedRoles { get; set; } = new();
    }
}

namespace TT.UI.Models
{
    public class TeamManageViewModel
    {
        public List<TeamMemberViewModel> Members { get; set; } = new();
        public AddStaffViewModel AddStaffForm { get; set; } = new();
    }
}

using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class TeamMemberViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public TenantRole TenantRole { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public string? StaffNumber { get; set; }
        public bool CanMakeDirectSale { get; set; }
    }
}

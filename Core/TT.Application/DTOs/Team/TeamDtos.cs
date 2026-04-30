using TT.Domain.Enums;

namespace TT.Application.Services
{
    public class TeamManageDto
    {
        public List<TeamMemberDto> Members { get; set; } = new();
    }

    public class TeamMemberDto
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

    public class AddStaffResultDto
    {
        public bool Succeeded { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class ChangeRoleResultDto
    {
        public bool Succeeded { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class ResetPasswordResultDto
    {
        public bool Succeeded { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class ToggleDirectSaleResultDto
    {
        public bool Succeeded { get; set; }
        public bool NewValue { get; set; }
        public string? ErrorMessage { get; set; }
    }
}

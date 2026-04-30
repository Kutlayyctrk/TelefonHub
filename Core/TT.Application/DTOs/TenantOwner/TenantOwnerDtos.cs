using TT.Domain.Enums;

namespace TT.Application.Services
{
    public class TenantOwnerListDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public int BranchCount { get; set; }
        public DataStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class TenantOwnerDetailDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public DataStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<TenantOwnerBranchDto> AssignedTenants { get; set; } = new();
    }

    public class TenantOwnerBranchDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
    }

    public class TenantOwnerAssignableTenantDto
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; } = "";
        public string Email { get; set; } = "";
    }
}

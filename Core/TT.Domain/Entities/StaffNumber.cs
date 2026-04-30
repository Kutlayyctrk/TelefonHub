using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class StaffNumber : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int StaffId { get; set; }
        public string Number { get; set; } = string.Empty; // e.g. "0003-001"

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser Staff { get; set; } = null!;
    }
}

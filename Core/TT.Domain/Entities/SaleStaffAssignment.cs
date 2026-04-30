using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class SaleStaffAssignment : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int SaleId { get; set; }
        public int StaffId { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual Sale Sale { get; set; } = null!;
        public virtual ApplicationUser Staff { get; set; } = null!;
    }
}

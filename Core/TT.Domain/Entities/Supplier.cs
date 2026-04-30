using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class Supplier : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string CompanyName { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public Enums.SupplierType SupplierType { get; set; }
        public string? Notes { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    }
}

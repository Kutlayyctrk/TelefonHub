using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class TenantSeedHistory
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string SeedName { get; set; } = null!;
        public DateTime AppliedOnUtc { get; set; }

        public virtual Tenant Tenant { get; set; } = null!;
    }
}

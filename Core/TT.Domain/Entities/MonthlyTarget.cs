using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class MonthlyTarget : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int Month { get; set; }  // 1-12
        public int Year { get; set; }
        public int? StaffId { get; set; } // null = store-wide target

        public decimal RevenueTarget { get; set; }
        public decimal ProfitTarget { get; set; }
        public int DeviceSalesTarget { get; set; }
        public int AccessorySalesTarget { get; set; }

        /// <summary>
        /// Primary tracking metric: "Gelir" (revenue) or "NetKar" (net profit).
        /// Null treated as "Gelir" for backward compatibility.
        /// </summary>
        public string? PrimaryMetric { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; } = null!;
        public virtual ApplicationUser? Staff { get; set; }
    }
}

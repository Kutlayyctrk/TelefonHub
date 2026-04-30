using System;
using System.Collections.Generic;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class TenantOwner : BaseEntity
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public SubscriptionPlan Plan { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }

        // Navigation Properties
        public virtual ApplicationUser User { get; set; }
        public virtual ICollection<Tenant> Tenants { get; set; }
    }
}

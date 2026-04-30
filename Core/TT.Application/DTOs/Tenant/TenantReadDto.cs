using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Tenant
{
    public class TenantReadDto : BaseDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }

        // Subscription Info
        public SubscriptionPlan Plan { get; set; }
        public DateTime TrialStartDate { get; set; }
        public DateTime TrialEndDate { get; set; }
        public DateTime? SubscriptionStartDate { get; set; }
        public DateTime? SubscriptionEndDate { get; set; }
        public string? AppliedPromoCode { get; set; }

        // Computed
        public bool IsTrialExpired => DateTime.UtcNow > TrialEndDate;
        public bool IsSubscriptionActive => Plan != SubscriptionPlan.Trial
            && SubscriptionEndDate.HasValue
            && SubscriptionEndDate.Value > DateTime.UtcNow;

        public bool IsPassive { get; set; }
    }
}

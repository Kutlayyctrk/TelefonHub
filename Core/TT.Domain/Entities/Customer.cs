
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class Customer:BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string? Email { get; set; }

        public virtual Tenant Tenant { get; set; }
        public virtual ICollection<Repair> Repairs { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class AccessoryCategory : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Name { get; set; }

        // Navigation Properties
        public virtual Tenant Tenant { get; set; }
        public virtual ICollection<Accessory> Accessories { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class DeviceModel:BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public int BrandId { get; set; }
        public string Name { get; set; }

        public virtual Tenant Tenant { get; set; }
        public virtual DeviceBrand Brand { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Tenant
{
    public class TenantDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}

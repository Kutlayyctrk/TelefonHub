using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Tenant
{
    public class TenantUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
    }
}

using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class ApplicationRole : IdentityRole<int>, IEntity
    {
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? PassiveDate { get; set; }
        public DataStatus Status { get; set; }
    }
}

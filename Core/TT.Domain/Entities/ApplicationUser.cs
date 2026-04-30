using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;

namespace TT.Domain.Entities
{
    public class ApplicationUser : IdentityUser<int>, IEntity
    {
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? PassiveDate { get; set; }
        public DataStatus Status { get; set; }

        public int? TenantId { get; set; }
        public string  FullName { get; set; }
        public TenantRole TenantRole { get; set; }
        public int? CreatedByUserId { get; set; }
        public DateTime? LastLoginDate { get; set; }

        // Satış Personeli için Doğrudan Satış Yetkisi
        public bool CanMakeDirectSale { get; set; }

        // TenantOwner (Multi-Branch Owner)
        public int? TenantOwnerId { get; set; }

       //Relational Properties
        public virtual Tenant? Tenant { get; set; }
        public virtual ApplicationUser? CreatedByUser { get; set; }
        public virtual TenantOwner? TenantOwner { get; set; }

    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class CustomerConfiguration:BaseConfiguration<Customer>
    {
        public override void Configure(EntityTypeBuilder<Customer> builder)
        {
            base.Configure(builder);
            builder.ToTable("Customers");
            builder.Property(x => x.FullName).IsRequired().HasMaxLength(70);
            builder.Property(x=>x.PhoneNumber).IsRequired().HasMaxLength(11);
            builder.Property(x => x.Email).HasMaxLength(100);

            builder.HasOne(x => x.Tenant).WithMany(x => x.Customers).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Repairs).WithOne(x => x.Customer).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.PhoneNumber);
        }
    }
}

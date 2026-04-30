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
    public class PartCategoryConfiguration:BaseConfiguration<PartCategory>
    {
        public override void Configure(EntityTypeBuilder<PartCategory> builder)
        {
            base.Configure(builder);
            builder.ToTable("PartCategories");
            builder.Property(x=>x.Name).IsRequired().HasMaxLength(50);

            builder.HasOne(x => x.Tenant).WithMany(x => x.PartCategories).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Parts).WithOne(x => x.Category).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
        }
    }
}

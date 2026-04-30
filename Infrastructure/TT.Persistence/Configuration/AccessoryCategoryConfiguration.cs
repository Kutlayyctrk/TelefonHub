using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class AccessoryCategoryConfiguration : BaseConfiguration<AccessoryCategory>
    {
        public override void Configure(EntityTypeBuilder<AccessoryCategory> builder)
        {
            base.Configure(builder);
            builder.ToTable("AccessoryCategories");
            builder.Property(x => x.Name).IsRequired().HasMaxLength(50);

            builder.HasOne(x => x.Tenant).WithMany(x => x.AccessoryCategories).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Accessories).WithOne(x => x.Category).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
        }
    }
}

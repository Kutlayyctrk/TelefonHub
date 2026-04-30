using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class DeviceBrandConfiguration : BaseConfiguration<DeviceBrand>
    {
        public override void Configure(EntityTypeBuilder<DeviceBrand> builder)
        {
            base.Configure(builder);

            builder.ToTable("DeviceBrands");

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(x => x.DeviceBrands)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.DeviceModels)
                .WithOne(x => x.Brand)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
        }
    }
}
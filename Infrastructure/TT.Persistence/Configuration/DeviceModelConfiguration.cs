using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class DeviceModelConfiguration : BaseConfiguration<DeviceModel>
    {
        public override void Configure(EntityTypeBuilder<DeviceModel> builder)
        {
            base.Configure(builder);

            builder.ToTable("DeviceModels");

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasOne(x => x.Tenant)
                .WithMany(x => x.DeviceModels)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Brand)
                .WithMany(x => x.DeviceModels)
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.BrandId);
        }
    }
}
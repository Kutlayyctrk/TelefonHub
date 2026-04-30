using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class QuickSaleAccessoryConfiguration : BaseConfiguration<QuickSaleAccessory>
    {
        public override void Configure(EntityTypeBuilder<QuickSaleAccessory> builder)
        {
            base.Configure(builder);

            builder.ToTable("QuickSaleAccessories");

            // Max 5 slots per tenant, each DisplayOrder unique
            builder.HasIndex(x => new { x.TenantId, x.DisplayOrder })
                .IsUnique();

            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Accessory)
                .WithMany()
                .HasForeignKey(x => x.AccessoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

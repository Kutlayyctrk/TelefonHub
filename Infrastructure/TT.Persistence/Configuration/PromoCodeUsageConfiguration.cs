using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class PromoCodeUsageConfiguration : BaseConfiguration<PromoCodeUsage>
    {
        public override void Configure(EntityTypeBuilder<PromoCodeUsage> builder)
        {
            base.Configure(builder);

            builder.ToTable("PromoCodeUsages");

            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.PromoCodeId, x.TenantId });
        }
    }
}

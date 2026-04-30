using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class PushSubscriptionConfiguration : BaseConfiguration<PushSubscription>
    {
        public override void Configure(EntityTypeBuilder<PushSubscription> builder)
        {
            base.Configure(builder);

            builder.ToTable("PushSubscriptions");

            builder.Property(x => x.UserId).IsRequired();
            builder.Property(x => x.Endpoint).IsRequired().HasMaxLength(2048);
            builder.Property(x => x.P256dh).IsRequired().HasMaxLength(512);
            builder.Property(x => x.Auth).IsRequired().HasMaxLength(512);

            builder.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasIndex(x => x.UserId);
            builder.HasIndex(x => x.Endpoint).IsUnique();
        }
    }
}

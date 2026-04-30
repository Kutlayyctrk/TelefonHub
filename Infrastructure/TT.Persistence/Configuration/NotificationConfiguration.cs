using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class NotificationConfiguration : BaseConfiguration<Notification>
    {
        public override void Configure(EntityTypeBuilder<Notification> builder)
        {
            base.Configure(builder);

            builder.ToTable("Notifications");

            builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            builder.Property(x => x.Type).IsRequired();
            builder.Property(x => x.TargetType).IsRequired();
            builder.Property(x => x.CreatedByUserId).IsRequired();
            builder.Property(x => x.TargetRole).IsRequired(false);
            builder.Property(x => x.Url).HasMaxLength(500).IsRequired(false);

            builder.HasOne(x => x.TargetTenant)
                .WithMany()
                .HasForeignKey(x => x.TargetTenantId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TargetTenantId);
            builder.HasIndex(x => x.TargetType);
            builder.HasIndex(x => x.CreatedDate);
            builder.HasIndex(x => x.TargetRole);
        }
    }
}

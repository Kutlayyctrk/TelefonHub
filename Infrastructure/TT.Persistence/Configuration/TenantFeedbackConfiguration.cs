using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class TenantFeedbackConfiguration : BaseConfiguration<TenantFeedback>
    {
        public override void Configure(EntityTypeBuilder<TenantFeedback> builder)
        {
            base.Configure(builder);

            builder.ToTable("TenantFeedbacks");

            builder.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            builder.Property(x => x.Type).IsRequired();
            builder.Property(x => x.FeedbackStatus).IsRequired();

            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.SubmittedByUser)
                .WithMany()
                .HasForeignKey(x => x.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.FeedbackStatus);
            builder.HasIndex(x => x.Type);
        }
    }
}

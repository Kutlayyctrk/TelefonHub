using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SaleDraftConfiguration : BaseConfiguration<SaleDraft>
    {
        public override void Configure(EntityTypeBuilder<SaleDraft> builder)
        {
            base.Configure(builder);

            builder.ToTable("SaleDrafts");

            builder.Property(x => x.CustomerName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.ItemsJson)
                .IsRequired()
                .HasColumnType("nvarchar(max)");

            builder.Property(x => x.EstimatedTotal)
                .HasColumnType("money");

            builder.Property(x => x.DraftStatus)
                .IsRequired();

            builder.Property(x => x.CreatedByUserId)
                .IsRequired();

            builder.Property(x => x.CompletedByUserId)
                .IsRequired(false);

            builder.Property(x => x.CompletedAt)
                .IsRequired(false);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.CompletedByUser)
                .WithMany()
                .HasForeignKey(x => x.CompletedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.DraftStatus);
            builder.HasIndex(x => x.CreatedDate);
        }
    }
}

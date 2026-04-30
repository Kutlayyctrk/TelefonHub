using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SupportConversationConfiguration : BaseConfiguration<SupportConversation>
    {
        public override void Configure(EntityTypeBuilder<SupportConversation> builder)
        {
            base.Configure(builder);

            builder.ToTable("SupportConversations");

            builder.Property(x => x.Subject)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.ConversationStatus)
                .IsRequired();

            builder.Property(x => x.LastMessageDate)
                .IsRequired();

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.ConversationStatus);
            builder.HasIndex(x => new { x.TenantId, x.ConversationStatus });
            builder.HasIndex(x => x.LastMessageDate);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(t => t.SupportConversations)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ClosedByUser)
                .WithMany()
                .HasForeignKey(x => x.ClosedByUserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

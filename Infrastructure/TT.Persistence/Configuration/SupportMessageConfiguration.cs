using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SupportMessageConfiguration : BaseConfiguration<SupportMessage>
    {
        public override void Configure(EntityTypeBuilder<SupportMessage> builder)
        {
            base.Configure(builder);

            builder.ToTable("SupportMessages");

            builder.Property(x => x.Message)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(x => x.IsFromAdmin)
                .IsRequired();

            builder.Property(x => x.IsRead)
                .IsRequired()
                .HasDefaultValue(false);

            // Indexes
            builder.HasIndex(x => x.ConversationId);
            builder.HasIndex(x => new { x.ConversationId, x.CreatedDate });
            builder.HasIndex(x => new { x.ConversationId, x.IsRead })
                .HasFilter("[IsRead] = 0");

            // Relationships
            builder.HasOne(x => x.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.SenderUser)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

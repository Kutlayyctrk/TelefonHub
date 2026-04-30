using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class NotificationReadConfiguration : IEntityTypeConfiguration<NotificationRead>
    {
        public void Configure(EntityTypeBuilder<NotificationRead> builder)
        {
            builder.ToTable("NotificationReads");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ReadDate).IsRequired();

            builder.HasOne(x => x.Notification)
                .WithMany(x => x.NotificationReads)
                .HasForeignKey(x => x.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new { x.NotificationId, x.UserId }).IsUnique();
            builder.HasIndex(x => x.UserId);
        }
    }
}

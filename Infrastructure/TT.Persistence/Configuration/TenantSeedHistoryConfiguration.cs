
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class TenantSeedHistoryConfiguration : IEntityTypeConfiguration<TenantSeedHistory>
    {
        public void Configure(EntityTypeBuilder<TenantSeedHistory> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.TenantId).IsRequired();
            builder.Property(x => x.SeedName).IsRequired().HasMaxLength(200);
            builder.Property(x => x.AppliedOnUtc).IsRequired();

            builder.HasIndex(x => new { x.TenantId, x.SeedName }).IsUnique();

            builder.HasOne(x => x.Tenant)
                   .WithMany()
                   .HasForeignKey(x => x.TenantId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
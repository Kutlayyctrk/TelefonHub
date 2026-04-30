using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class StaffNumberConfiguration : BaseConfiguration<StaffNumber>
    {
        public override void Configure(EntityTypeBuilder<StaffNumber> builder)
        {
            base.Configure(builder);

            builder.ToTable("StaffNumbers");

            builder.Property(x => x.Number)
                .IsRequired()
                .HasMaxLength(20);

            // Unique staff number per tenant
            builder.HasIndex(x => new { x.TenantId, x.Number })
                .IsUnique();

            // One staff number per staff per tenant
            builder.HasIndex(x => new { x.TenantId, x.StaffId })
                .IsUnique();

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Staff)
                .WithMany()
                .HasForeignKey(x => x.StaffId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

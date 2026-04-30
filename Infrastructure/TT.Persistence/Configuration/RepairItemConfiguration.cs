using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class RepairItemConfiguration : BaseConfiguration<RepairItem>
    {
        public override void Configure(EntityTypeBuilder<RepairItem> builder)
        {
            base.Configure(builder);

            builder.ToTable("RepairItems");

            builder.Property(x => x.Quantity)
                .IsRequired();

            builder.Property(x => x.UnitPurchasePrice)
                .IsRequired()
                .HasColumnType("money");

            // Relationships
            builder.HasOne(x => x.Repair)
                .WithMany(x => x.RepairItems)
                .HasForeignKey(x => x.RepairId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Part)
                .WithMany(x => x.RepairItems)
                .HasForeignKey(x => x.PartId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(x => x.RepairId);
            builder.HasIndex(x => x.PartId);
            builder.HasIndex(x => x.TenantId);

            // Tenant relationship
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
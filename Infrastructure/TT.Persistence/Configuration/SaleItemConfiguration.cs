using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SaleItemConfiguration : BaseConfiguration<SaleItem>
    {
        public override void Configure(EntityTypeBuilder<SaleItem> builder)
        {
            base.Configure(builder);

            builder.ToTable("SaleItems");

            builder.Property(x => x.ItemType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.ItemName)
                .IsRequired()
                .HasMaxLength(300);

            builder.Property(x => x.UnitPrice)
                .HasColumnType("money");

            builder.Property(x => x.UnitCost)
                .HasColumnType("money");

            builder.Property(x => x.TotalPrice)
                .HasColumnType("money");

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(x => x.SaleId);
            builder.HasIndex(x => x.TenantId);
        }
    }
}

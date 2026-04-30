using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SaleConfiguration : BaseConfiguration<Sale>
    {
        public override void Configure(EntityTypeBuilder<Sale> builder)
        {
            base.Configure(builder);

            builder.ToTable("Sales");

            builder.Property(x => x.SaleType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.PaymentType)
                .HasMaxLength(50);

            builder.Property(x => x.CustomerName)
                .HasMaxLength(200);

            builder.Property(x => x.CustomerPhone)
                .HasMaxLength(20);

            builder.Property(x => x.SubTotal)
                .HasColumnType("money");

            builder.Property(x => x.VatPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.CommissionPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.VatAmount)
                .HasColumnType("money");

            builder.Property(x => x.CommissionAmount)
                .HasColumnType("money");

            builder.Property(x => x.GrandTotal)
                .HasColumnType("money");

            builder.Property(x => x.CancellationReason)
                .HasMaxLength(500);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(x => x.SaleItems)
                .WithOne(x => x.Sale)
                .HasForeignKey(x => x.SaleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.CustomerId);
            builder.HasIndex(x => x.CreatedDate);
        }
    }
}

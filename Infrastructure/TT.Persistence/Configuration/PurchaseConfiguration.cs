using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class PurchaseConfiguration : BaseConfiguration<Purchase>
    {
        public override void Configure(EntityTypeBuilder<Purchase> builder)
        {
            base.Configure(builder);

            builder.ToTable("Purchases");

            builder.Property(x => x.PurchaseType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.InvoiceNumber)
                .HasMaxLength(100);

            builder.Property(x => x.Notes)
                .HasMaxLength(1000);

            builder.Property(x => x.TotalAmount)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.IsDeferred)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.IsPaid)
                .IsRequired()
                .HasDefaultValue(false);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(x => x.Purchases)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Supplier)
                .WithMany(x => x.Purchases)
                .HasForeignKey(x => x.SupplierId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Property(x => x.IsCancelled)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.CancellationReason)
                .HasMaxLength(500);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.SupplierId);
            builder.HasIndex(x => x.IsDeferred);
            builder.HasIndex(x => x.IsPaid);
            builder.HasIndex(x => x.DueDate);
            builder.HasIndex(x => x.IsCancelled);
        }
    }
}

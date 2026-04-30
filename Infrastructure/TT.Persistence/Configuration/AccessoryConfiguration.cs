using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class AccessoryConfiguration : BaseConfiguration<Accessory>
    {
        public override void Configure(EntityTypeBuilder<Accessory> builder)
        {
            base.Configure(builder);
            builder.ToTable("Accessories");
            builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Description).HasMaxLength(500).IsRequired(false);
            builder.Property(x => x.PurchasePrice).IsRequired().HasColumnType("money");
            builder.Property(x => x.SalePrice).IsRequired().HasColumnType("money");
            builder.Property(x => x.StockQuantity).IsRequired();
            builder.Property(x => x.MinStockLevel).IsRequired();
            builder.Property(x => x.TotalSoldQuantity).IsRequired().HasDefaultValue(0);
            builder.Property(x => x.TotalSoldRevenue).IsRequired().HasColumnType("money").HasDefaultValue(0m);
            builder.Property(x => x.LastSoldDate).IsRequired(false);

            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.HasOne(x => x.Tenant).WithMany(x => x.Accessories).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Category).WithMany(x => x.Accessories).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.CategoryId);
            builder.HasIndex(x => x.StockQuantity);

            // Barcode
            builder.Property(x => x.BarcodeNumber)
                .HasMaxLength(15);

            builder.HasIndex(x => x.BarcodeNumber)
                .IsUnique()
                .HasFilter("[BarcodeNumber] IS NOT NULL");
        }
    }
}

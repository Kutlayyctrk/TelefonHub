using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class PartConfiguration:BaseConfiguration<Part>
    {
        public override void Configure(EntityTypeBuilder<Part> builder)
        {
            base.Configure(builder);
            builder.ToTable("Parts");
            builder.Property(x=>x.Name).IsRequired().HasMaxLength(100);
            builder.Property(x => x.PurchasePrice).IsRequired().HasColumnType("money");
            builder.Property(x => x.SalePrice).IsRequired().HasColumnType("money");
            builder.Property(x => x.StockQuantity).IsRequired();
            builder.Property(x => x.MinStockLevel).IsRequired();

            builder.Property(x => x.RowVersion).IsRowVersion();

            builder.HasOne(x=>x.Tenant).WithMany(x=>x.Parts).HasForeignKey(x=>x.TenantId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x=>x.Category).WithMany(x=>x.Parts).HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.RepairItems).WithOne(x => x.Part).HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Restrict);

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

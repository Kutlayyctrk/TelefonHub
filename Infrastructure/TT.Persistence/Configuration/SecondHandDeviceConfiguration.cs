using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class DeviceConfiguration : BaseConfiguration<Device>
    {
        public override void Configure(EntityTypeBuilder<Device> builder)
        {
            base.Configure(builder);

            builder.ToTable("Devices");

            builder.Property(x => x.IMEI)
                .HasMaxLength(20);

            builder.Property(x => x.Condition)
                .HasMaxLength(10);

            builder.Property(x => x.Category)
                .HasMaxLength(20);

            builder.Property(x => x.CustomModelName)
                .HasMaxLength(100);

            builder.Property(x => x.PurchasePrice)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.SalePrice)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.BuyerName)
                .HasMaxLength(70);

            builder.Property(x => x.BuyerPhone)
                .HasMaxLength(11);

            builder.Property(x => x.Storage)
                .HasMaxLength(20);

            builder.Property(x => x.DevicePhoto1Url)
                .HasMaxLength(500);

            builder.Property(x => x.DevicePhoto2Url)
                .HasMaxLength(500);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(x => x.Devices)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Brand)
                .WithMany()
                .HasForeignKey(x => x.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Model)
                .WithMany()
                .HasForeignKey(x => x.ModelId)
                .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.IMEI)
                .IsUnique()
                .HasFilter("[IMEI] IS NOT NULL AND [IMEI] <> '' AND [IsSold] = 0");
            builder.HasIndex(x => x.IsSold);
            builder.HasIndex(x => x.IsSecondHand);

            // Barcode
            builder.Property(x => x.BarcodeNumber)
                .HasMaxLength(15);

            builder.HasIndex(x => x.BarcodeNumber)
                .IsUnique()
                .HasFilter("[BarcodeNumber] IS NOT NULL");

            // Payment & Tax
            builder.Property(x => x.PaymentType)
                .HasMaxLength(20);

            builder.Property(x => x.VatPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.CommissionPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.VatAmount)
                .HasColumnType("money");

            builder.Property(x => x.CommissionAmount)
                .HasColumnType("money");

            builder.Property(x => x.AdditionalCost)
                .HasColumnType("money")
                .HasDefaultValue(0m);
        }
    }
}
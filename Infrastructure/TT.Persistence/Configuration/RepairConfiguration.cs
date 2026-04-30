using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;
using TT.Persistence.Configuration;

namespace TT.Persistence.Configuration;

public class RepairConfiguration : BaseConfiguration<Repair>
{
    public override void Configure(EntityTypeBuilder<Repair> builder)
    {
        base.Configure(builder);

        builder.ToTable("Repairs");

        builder.Property(x => x.RepairTrackingNumber)
            .HasMaxLength(20)
            .IsRequired(false);

        builder.Property(x => x.DeviceColor)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(x => x.FaultDescription)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(x => x.IMEI)
            .HasMaxLength(20);

        builder.Property(x => x.DevicePassword)
            .HasMaxLength(500);

        builder.Property(x => x.FrontPhotoUrl)
            .HasMaxLength(500);

        builder.Property(x => x.BackPhotoUrl)
            .HasMaxLength(500);

        builder.Property(x => x.EstimatedPrice)
            .HasColumnType("money");

        builder.Property(x => x.RepairPrice)
            .HasColumnType("money");

        builder.Property(x => x.TotalCost)
            .HasColumnType("money");

        builder.Property(x => x.TotalProfit)
            .HasColumnType("money");

        builder.Property(x => x.TechnicianNotes)
            .HasMaxLength(2000);

        builder.Property(x => x.CancellationReason)
            .HasMaxLength(1000);

        builder.Property(x => x.VatPercent)
            .HasPrecision(5, 2);

        builder.Property(x => x.CommissionPercent)
            .HasPrecision(5, 2);

        builder.Property(x => x.VatAmount)
            .HasColumnType("money");

        builder.Property(x => x.CommissionAmount)
            .HasColumnType("money");

        builder.Property(x => x.DeliveryDeadline)
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.Tenant)
            .WithMany(x => x.Repairs)
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Repairs)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DeviceBrand)
            .WithMany()
            .HasForeignKey(x => x.DeviceBrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DeviceModel)
            .WithMany()
            .HasForeignKey(x => x.DeviceModelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.RepairItems)
            .WithOne(x => x.Repair)
            .HasForeignKey(x => x.RepairId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => x.TenantId);
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => new { x.TenantId, x.RepairTrackingNumber })
            .IsUnique()
            .HasFilter("[RepairTrackingNumber] IS NOT NULL");
        builder.HasIndex(x => x.RepairStatus);
        builder.HasIndex(x => x.CreatedDate);
        builder.HasIndex(x => x.PaymentDate);
    }
}
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class WasteRecordConfiguration : BaseConfiguration<WasteRecord>
    {
        public override void Configure(EntityTypeBuilder<WasteRecord> builder)
        {
            base.Configure(builder);

            builder.ToTable("WasteRecords");

            builder.Property(x => x.ItemType)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(x => x.ItemName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.Quantity)
                .IsRequired();

            builder.Property(x => x.UnitCost)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.TotalCost)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.Reason)
                .HasMaxLength(500);

            builder.Property(x => x.WasteStatus)
                .IsRequired();

            builder.Property(x => x.CreatedByUserId)
                .IsRequired();

            builder.Property(x => x.ApprovedByUserId)
                .IsRequired(false);

            builder.Property(x => x.ApprovedAt)
                .IsRequired(false);

            builder.Property(x => x.RejectionNote)
                .HasMaxLength(500);

            builder.Property(x => x.ExpenseId)
                .IsRequired(false);

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ApprovedByUser)
                .WithMany()
                .HasForeignKey(x => x.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            builder.HasOne(x => x.Expense)
                .WithMany()
                .HasForeignKey(x => x.ExpenseId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Indexes
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.WasteStatus);
            builder.HasIndex(x => x.CreatedDate);
            builder.HasIndex(x => x.ItemType);
        }
    }
}

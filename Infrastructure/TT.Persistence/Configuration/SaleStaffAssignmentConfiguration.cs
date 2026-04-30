using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SaleStaffAssignmentConfiguration : BaseConfiguration<SaleStaffAssignment>
    {
        public override void Configure(EntityTypeBuilder<SaleStaffAssignment> builder)
        {
            base.Configure(builder);

            builder.ToTable("SaleStaffAssignments");

            // One assignment per sale
            builder.HasIndex(x => new { x.TenantId, x.SaleId })
                .IsUnique();

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Sale)
                .WithMany()
                .HasForeignKey(x => x.SaleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Staff)
                .WithMany()
                .HasForeignKey(x => x.StaffId)
                .OnDelete(DeleteBehavior.Restrict);

            // Index for staff lookups
            builder.HasIndex(x => x.StaffId);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class MonthlyTargetConfiguration : BaseConfiguration<MonthlyTarget>
    {
        public override void Configure(EntityTypeBuilder<MonthlyTarget> builder)
        {
            base.Configure(builder);

            builder.ToTable("MonthlyTargets");

            builder.Property(x => x.RevenueTarget)
                .HasColumnType("money");

            builder.Property(x => x.ProfitTarget)
                .HasColumnType("money");

            builder.Property(x => x.PrimaryMetric)
                .HasMaxLength(20);

            // One target per tenant+month+year+staff combination
            builder.HasIndex(x => new { x.TenantId, x.Year, x.Month, x.StaffId })
                .IsUnique();

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Staff)
                .WithMany()
                .HasForeignKey(x => x.StaffId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}

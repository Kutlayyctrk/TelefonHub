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
    public class TenantConfiguration:BaseConfiguration<Tenant>
    {
        public override void Configure(EntityTypeBuilder<Tenant> builder)
        {
            base.Configure(builder);
            builder.ToTable("Tenants");
            builder.Property(t => t.CompanyName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(t => t.Slug)
                .HasMaxLength(120);

            builder.HasIndex(t => t.Slug)
                .IsUnique()
                .HasFilter("[Slug] IS NOT NULL");

            builder.Property(x=>x.Phone).IsRequired().HasMaxLength(11);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(100);

            builder.HasIndex(t => t.Phone)
                .IsUnique();

            builder.HasIndex(t => t.Email)
                .IsUnique();

            builder.Property(x => x.Address).IsRequired().HasMaxLength(500);

            // Konum (Market modülü)
            builder.Property(x => x.City).HasMaxLength(50);
            builder.Property(x => x.District).HasMaxLength(50);

            // Plan Limits
            builder.Property(x => x.MaxRepairs).HasDefaultValue(0);
            builder.Property(x => x.MaxCustomers).HasDefaultValue(0);
            builder.Property(x => x.MaxUsers).HasDefaultValue(0);
            builder.Property(x => x.MaxDevices).HasDefaultValue(0);
            builder.Property(x => x.MaxBranches).HasDefaultValue(1);
            builder.Property(x => x.MaxSalesPersonnel).HasDefaultValue(0);

            // Feature Flags
            builder.Property(x => x.HasReports).HasDefaultValue(false);
            builder.Property(x => x.HasDetailedReports).HasDefaultValue(false);
            builder.Property(x => x.HasExpenseManagement).HasDefaultValue(false);
            builder.Property(x => x.HasStaffRoles).HasDefaultValue(false);
            builder.Property(x => x.HasStaffGoals).HasDefaultValue(false);
            builder.Property(x => x.PrioritySupport).HasDefaultValue(false);
            builder.Property(x => x.HasMobileBarcodeSales).HasDefaultValue(false);
            builder.Property(x => x.HasSuspiciousTransaction).HasDefaultValue(false);

            // Profit Visibility
            builder.Property(x => x.ManagerCanViewProfit).HasDefaultValue(true);

            // Pricing
            builder.Property(x => x.ExtraBranchYearlyPrice).HasColumnType("decimal(18,2)");

            // Usage Tracking
            builder.Property(x => x.CurrentRepairsThisMonth).HasDefaultValue(0);
            builder.Property(x => x.CurrentBarcodesThisMonth).HasDefaultValue(0);
            builder.Property(x => x.CurrentSMSThisMonth).HasDefaultValue(0);
            builder.Property(x => x.CurrentPDFsThisMonth).HasDefaultValue(0);

            // Plan Definition FK
            builder.HasOne(x => x.SubscriptionPlanDefinition)
                .WithMany()
                .HasForeignKey(x => x.SubscriptionPlanDefinitionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(x => x.Users).WithOne(x => x.Tenant).HasForeignKey(x => x.TenantId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x=>x.Customers).WithOne(x=>x.Tenant).HasForeignKey(x=>x.TenantId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class MarketListingConfiguration : BaseConfiguration<MarketListing>
    {
        public override void Configure(EntityTypeBuilder<MarketListing> builder)
        {
            base.Configure(builder);

            builder.ToTable("MarketListings");

            builder.Property(x => x.DealerPrice)
                .IsRequired()
                .HasColumnType("money");

            builder.Property(x => x.City)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.District)
                .HasMaxLength(50);

            builder.Property(x => x.ContactName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.ContactPhone)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(x => x.ContactEmail)
                .HasMaxLength(100);

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.BrandName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.ModelName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Storage)
                .HasMaxLength(20);

            builder.Property(x => x.Color)
                .HasMaxLength(50);

            builder.Property(x => x.Condition)
                .HasMaxLength(10);

            builder.Property(x => x.Category)
                .HasMaxLength(20);

            builder.Property(x => x.Origin)
                .HasMaxLength(20);

            builder.Property(x => x.Photo1Url)
                .HasMaxLength(500);

            builder.Property(x => x.Photo2Url)
                .HasMaxLength(500);

            // Indexes for search performance
            builder.HasIndex(x => x.City);
            builder.HasIndex(x => x.District);
            builder.HasIndex(x => x.BrandName);
            builder.HasIndex(x => x.IsActive);
            builder.HasIndex(x => new { x.IsActive, x.City });
            builder.HasIndex(x => new { x.IsSold, x.SoldAt });

            // Relationships
            builder.HasOne(x => x.Tenant)
                .WithMany(t => t.MarketListings)
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Device)
                .WithMany()
                .HasForeignKey(x => x.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class TenantOwnerConfiguration : BaseConfiguration<TenantOwner>
    {
        public override void Configure(EntityTypeBuilder<TenantOwner> builder)
        {
            base.Configure(builder);
            builder.ToTable("TenantOwners");

            builder.Property(x => x.FullName).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(100);

            builder.HasOne(x => x.User)
                .WithOne()
                .HasForeignKey<TenantOwner>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Tenants)
                .WithOne(x => x.Owner)
                .HasForeignKey(x => x.TenantOwnerId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class PromoCodeConfiguration : BaseConfiguration<PromoCode>
    {
        public override void Configure(EntityTypeBuilder<PromoCode> builder)
        {
            base.Configure(builder);

            builder.ToTable("PromoCodes");

            builder.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.DiscountPercent)
                .HasColumnType("decimal(5,2)");

            builder.HasIndex(x => x.Code).IsUnique();

            builder.HasMany(x => x.Usages)
                .WithOne(x => x.PromoCode)
                .HasForeignKey(x => x.PromoCodeId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class BarcodeSequenceConfiguration : IEntityTypeConfiguration<BarcodeSequence>
    {
        public void Configure(EntityTypeBuilder<BarcodeSequence> builder)
        {
            builder.ToTable("BarcodeSequences");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.LastNumber)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(x => x.UpdatedAt)
                .IsRequired();
        }
    }
}

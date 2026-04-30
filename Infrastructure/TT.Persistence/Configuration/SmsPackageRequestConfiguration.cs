using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SmsPackageRequestConfiguration : BaseConfiguration<SmsPackageRequest>
    {
        public override void Configure(EntityTypeBuilder<SmsPackageRequest> builder)
        {
            base.Configure(builder);

            builder.ToTable("SmsPackageRequests");

            builder.Property(x => x.ReceiptFilePath).HasMaxLength(500);
            builder.Property(x => x.RequestDate).IsRequired();
            builder.Property(x => x.RequestStatus).IsRequired();
            builder.Property(x => x.RejectedReason).HasMaxLength(500);
            builder.Property(x => x.Notes).HasMaxLength(500);

            builder.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.RequestStatus);
        }
    }
}

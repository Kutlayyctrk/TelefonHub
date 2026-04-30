using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class SuperAdminAuditLogConfiguration : IEntityTypeConfiguration<SuperAdminAuditLog>
    {
        public void Configure(EntityTypeBuilder<SuperAdminAuditLog> builder)
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.SuperAdminEmail).IsRequired().HasMaxLength(256);
            builder.Property(x => x.TenantName).IsRequired().HasMaxLength(200);
            builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
            builder.Property(x => x.IpAddress).HasMaxLength(45);
            builder.HasIndex(x => x.SuperAdminUserId);
            builder.HasIndex(x => x.TenantId);
            builder.HasIndex(x => x.CreatedDate);
        }
    }
}

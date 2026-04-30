using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TT.Domain.Entities;

namespace TT.Persistence.Configuration
{
    public class DistributedLockConfiguration : IEntityTypeConfiguration<DistributedLock>
    {
        public void Configure(EntityTypeBuilder<DistributedLock> builder)
        {
            builder.ToTable("DistributedLocks");
            builder.HasKey(x => x.LockName);
            builder.Property(x => x.LockName).HasMaxLength(256);
            builder.Property(x => x.HeldBy).HasMaxLength(256);
            builder.Property(x => x.AcquiredAt).IsRequired();
            builder.Property(x => x.ExpiresAt).IsRequired();
        }
    }
}

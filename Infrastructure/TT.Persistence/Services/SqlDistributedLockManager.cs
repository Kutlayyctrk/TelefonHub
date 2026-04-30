using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace TT.Persistence.Services
{
    public class SqlDistributedLockManager : ISqlDistributedLockManager
    {
        private readonly AppDbContext _context;
        private readonly ILogger<SqlDistributedLockManager> _logger;

        public SqlDistributedLockManager(AppDbContext context, ILogger<SqlDistributedLockManager> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> TryAcquireLockAsync(string lockName, string instanceId, TimeSpan leaseDuration, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            try
            {
                var existing = await _context.DistributedLocks
                    .FirstOrDefaultAsync(l => l.LockName == lockName, cancellationToken);

                if (existing != null)
                {
                    if (existing.ExpiresAt > now)
                    {
                        _logger.LogWarning("Lock '{LockName}' is held by '{HeldBy}' until {ExpiresAt}. Skipping.", lockName, existing.HeldBy, existing.ExpiresAt);
                        return false;
                    }

                    // Lock expired – take ownership
                    existing.HeldBy = instanceId;
                    existing.AcquiredAt = now;
                    existing.ExpiresAt = now.Add(leaseDuration);
                }
                else
                {
                    _context.DistributedLocks.Add(new DistributedLock
                    {
                        LockName = lockName,
                        HeldBy = instanceId,
                        AcquiredAt = now,
                        ExpiresAt = now.Add(leaseDuration)
                    });
                }

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error acquiring lock '{LockName}' for instance '{InstanceId}'.", lockName, instanceId);
                return false;
            }
        }

        public async Task ReleaseLockAsync(string lockName, string instanceId, CancellationToken cancellationToken = default)
        {
            try
            {
                var existing = await _context.DistributedLocks
                    .FirstOrDefaultAsync(l => l.LockName == lockName && l.HeldBy == instanceId, cancellationToken);

                if (existing != null)
                {
                    _context.DistributedLocks.Remove(existing);
                    await _context.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation("Released lock '{LockName}' for instance '{InstanceId}'.", lockName, instanceId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing lock '{LockName}' for instance '{InstanceId}'.", lockName, instanceId);
            }
        }
    }
}

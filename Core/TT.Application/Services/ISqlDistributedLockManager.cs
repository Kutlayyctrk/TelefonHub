using System;
using System.Threading;
using System.Threading.Tasks;

namespace TT.Application.Services
{
    public interface ISqlDistributedLockManager
    {
        Task<bool> TryAcquireLockAsync(string lockName, string instanceId, TimeSpan leaseDuration, CancellationToken cancellationToken = default);
        Task ReleaseLockAsync(string lockName, string instanceId, CancellationToken cancellationToken = default);
    }
}

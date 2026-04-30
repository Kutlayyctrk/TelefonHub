using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TT.Application.Services;

namespace TT.Persistence.Services
{
    public class MonthlyUsageResetService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MonthlyUsageResetService> _logger;
        private readonly string _instanceId = $"{Environment.MachineName}_{Guid.NewGuid():N}";

        public MonthlyUsageResetService(
            IServiceScopeFactory scopeFactory,
            ILogger<MonthlyUsageResetService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("MonthlyUsageResetService started (Instance={InstanceId}).", _instanceId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var lockScope = _scopeFactory.CreateScope();
                    SqlDistributedLockManager lockManager = lockScope.ServiceProvider.GetRequiredService<SqlDistributedLockManager>();
                    const string lockName = "MonthlyUsageResetService";

                    if (await lockManager.TryAcquireLockAsync(lockName, _instanceId, TimeSpan.FromMinutes(50), stoppingToken))
                    {
                        try
                        {
                            await ResetIfNewMonthAsync(stoppingToken);
                        }
                        finally
                        {
                            await lockManager.ReleaseLockAsync(lockName, _instanceId, stoppingToken);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("MonthlyUsageResetService: another instance holds the lock. Skipping this cycle.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error resetting monthly usage counters.");
                }

                // Check every hour
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task ResetIfNewMonthAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            IFeatureAccessService featureAccessService = scope.ServiceProvider.GetRequiredService<IFeatureAccessService>();

            await featureAccessService.ResetAllTenantsMonthlyUsageAsync();

            _logger.LogInformation("Monthly usage reset check completed at {Time}.", DateTime.UtcNow);
        }
    }
}

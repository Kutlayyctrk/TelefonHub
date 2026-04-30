using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TT.Application.Services;

namespace TT.Persistence.Services
{
    public class MarketListingCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MarketListingCleanupService> _logger;

        public MarketListingCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<MarketListingCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("MarketListingCleanupService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    IMarketService marketService = scope.ServiceProvider.GetRequiredService<IMarketService>();
                    await marketService.CleanupSoldListingsAsync();
                    _logger.LogInformation("MarketListingCleanupService: sold listings cleanup completed.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "MarketListingCleanupService: error during cleanup.");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}

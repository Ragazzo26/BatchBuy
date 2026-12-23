using BatchBuy.Services;

namespace BatchBuy.BackgroundServices;

public class CampaignSchedulerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CampaignSchedulerHostedService> _logger;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(45);

    public CampaignSchedulerHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<CampaignSchedulerHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CampaignSchedulerHostedService started.");

        // Slight initial delay so startup migrations/seeding complete first
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var lifecycle = scope.ServiceProvider.GetRequiredService<CampaignLifecycleService>();
                await lifecycle.ProcessAllAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CampaignSchedulerHostedService loop.");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}

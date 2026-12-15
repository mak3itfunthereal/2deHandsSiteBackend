namespace Eindproject.Services;

/// <summary>
/// Periodically checks expired auction deadlines and closes them in the background.
/// </summary>
public class AuctionExpiryWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AuctionExpiryWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var closingService = scope.ServiceProvider.GetRequiredService<IAuctionClosingService>();
                var closed = await closingService.CloseExpiredAuctionsAsync(stoppingToken);
                if (closed > 0)
                {
                    logger.LogInformation("AuctionExpiryWorker closed {Count} expired auction(s).", closed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "AuctionExpiryWorker encountered an error while closing expired auctions.");
            }

            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }
}

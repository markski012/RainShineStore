using OpenIddict.Abstractions;

namespace RainShineStore.IdentityService.Api.Workers
{
    /// <summary>
    /// Periodically prunes expired or revoked tokens and authorizations from the database
    /// to prevent unbounded table growth. Runs every 6 hours.
    /// </summary>
    public class OpenIddictTokenCleanupWorker(
        IServiceProvider serviceProvider,
        ILogger<OpenIddictTokenCleanupWorker> logger) : BackgroundService
    {
        private static readonly TimeSpan _interval = TimeSpan.FromHours(6);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Initial delay to let the app warm up
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope = serviceProvider.CreateAsyncScope();

                    var tokenManager = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                    var authManager = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();

                    // Prune tokens and authorizations older than 14 days that are expired/revoked/redeemed
                    var threshold = DateTimeOffset.UtcNow.AddDays(-14);
                    await tokenManager.PruneAsync(threshold, stoppingToken);
                    await authManager.PruneAsync(threshold, stoppingToken);

                    logger.LogInformation("Token cleanup completed. Pruned entries older than {Threshold:O}.", threshold);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Token cleanup worker encountered an error.");
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }
    }
}

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.OrderProcessor.Events;

namespace RainShineStore.OrderProcessor.Services
{
    public class GracePeriodManagerService(
        IOptions<BackgroundTaskOptions> options,
        IConfiguration configuration,
        IEventBus eventBus,
        ILogger<GracePeriodManagerService> logger
        ) : BackgroundService
    {
        private readonly BackgroundTaskOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        private readonly string _connectionString = configuration.GetConnectionString("orderingdb")
            ?? configuration.GetConnectionString("OrderingDb")
            ?? throw new InvalidOperationException("ConnectionStrings:orderingdb is not configured.");

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var delayTime = TimeSpan.FromSeconds(_options.CheckUpdateTime > 0 ? _options.CheckUpdateTime : 15);

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("GracePeriodManagerService is starting. Check interval: {CheckUpdateTime}s, Grace period: {GracePeriodTime}m",
                    delayTime.TotalSeconds, _options.GracePeriodTime);
                stoppingToken.Register(() => logger.LogDebug("GracePeriodManagerService background task is stopping."));
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug("GracePeriodManagerService background task is doing background work.");
                }

                await CheckConfirmedGracePeriodOrders();

                await Task.Delay(delayTime, stoppingToken);
            }

            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("GracePeriodManagerService background task is stopping.");
            }
        }

        private async Task CheckConfirmedGracePeriodOrders()
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Checking confirmed grace period orders");
            }

            var orderIds = await GetConfirmedGracePeriodOrders();

            foreach (var orderId in orderIds)
            {
                var confirmGracePeriodEvent = new GracePeriodConfirmedIntegrationEvent(orderId);

                logger.LogInformation("Publishing integration event: {IntegrationEventId} - ({@IntegrationEvent})", confirmGracePeriodEvent.Id, confirmGracePeriodEvent);

                await eventBus.PublishAsync(confirmGracePeriodEvent);
            }
        }

        private async ValueTask<List<int>> GetConfirmedGracePeriodOrders()
        {
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                using var command = conn.CreateCommand();
                command.CommandText = """
                    SELECT [Id]
                    FROM [ordering].[orders]
                    WHERE [OrderDate] <= DATEADD(minute, -@GracePeriodMinutes, SYSUTCDATETIME())
                      AND [OrderStatus] = 'Submitted'
                    """;
                command.Parameters.AddWithValue("@GracePeriodMinutes", _options.GracePeriodTime);

                List<int> ids = [];

                await conn.OpenAsync();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    ids.Add(reader.GetInt32(0));
                }

                return ids;
            }
            catch (SqlException exception)
            {
                logger.LogError(exception, "Fatal error establishing database connection");
            }

            return [];
        }
    }
}

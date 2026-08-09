using Azure.Identity;
using Microsoft.Azure.StackExchangeRedis;
using StackExchange.Redis;

namespace RainShineStore.Basket.Api.Services
{
    /// <summary>
    /// Redis Connection Service with Built-in Auto Token Refresh using DefaultAzureCredential
    /// </summary>
    public class RedisConnectionService : IDisposable
    {
        private readonly IConfiguration _configuration;
        private ConnectionMultiplexer _connectionMultiplexer;
        private readonly SemaphoreSlim _connectionSemaphore = new(1, 1);
        private readonly ILogger<RedisConnectionService> _logger;

        public RedisConnectionService(IConfiguration configuration, ILogger<RedisConnectionService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<IDatabase> GetDatabaseAsync()
        {
            if (_connectionMultiplexer == null || !_connectionMultiplexer.IsConnected)
            {
                await _connectionSemaphore.WaitAsync();
                try
                {
                    if (_connectionMultiplexer == null || !_connectionMultiplexer.IsConnected)
                    {
                        await InitializeConnectionAsync();
                    }
                }
                finally
                {
                    _connectionSemaphore.Release();
                }
            }

            return _connectionMultiplexer.GetDatabase();
        }

        private async Task InitializeConnectionAsync()
        {
            // Aspire injects local Redis connection string as ConnectionStrings:redis (e.g. "localhost:PORT").
            var aspireConnectionString = _configuration.GetConnectionString("redis");
            if (!string.IsNullOrWhiteSpace(aspireConnectionString))
            {
                _connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(aspireConnectionString);
                _logger.LogInformation("Redis connection established via Aspire connection string");
                return;
            }

            // Fall back to Azure Cache for Redis with Managed Identity.
            var hostName = _configuration["Redis:HostName"];

            if (string.IsNullOrEmpty(hostName))
            {
                throw new InvalidOperationException("Redis not configured. Provide ConnectionStrings:redis or Redis:HostName in configuration.");
            }

            // Automatic token refresh is enabled by default
            var azureCacheOptions = new AzureCacheOptions
            {
                TokenCredential = new DefaultAzureCredential()
            };

            var configurationOptions = await ConfigurationOptions
                .Parse($"{hostName}:6380")
                .ConfigureForAzureAsync(azureCacheOptions);

            configurationOptions.AbortOnConnectFail = false; // Critical for production resilience

            var oldConnection = _connectionMultiplexer;
            _connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(configurationOptions);
            oldConnection?.Dispose();

            _logger.LogInformation("Redis connection established successfully to {HostName}", hostName);
        }

        public void Dispose()
        {
            _connectionMultiplexer?.Dispose();
            _connectionSemaphore?.Dispose();
        }
    }
}

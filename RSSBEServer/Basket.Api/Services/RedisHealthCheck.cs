using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RainShineStore.Basket.Api.Services
{
    public sealed class RedisHealthCheck(RedisConnectionService redisConnection) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var database = await redisConnection.GetDatabaseAsync();
                await database.PingAsync();
                return HealthCheckResult.Healthy();
            }
            catch (Exception exception)
            {
                return HealthCheckResult.Unhealthy("Redis is unavailable.", exception);
            }
        }
    }
}

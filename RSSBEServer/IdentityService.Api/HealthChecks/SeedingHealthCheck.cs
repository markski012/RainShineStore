using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RainShineStore.IdentityService.Api.HealthChecks
{
    /// <summary>
    /// Tracks OpenIddict seed progress.
    /// - Pending  → Unhealthy  (seeding in progress, dependants wait)
    /// - Seeded   → Healthy    (all seed steps completed)
    /// - Failed   → Degraded   (seeding failed after all retries; dependants can still start)
    /// </summary>
    public class SeedingHealthCheck : IHealthCheck
    {
        private enum SeedState { Pending, Seeded, Failed }
        private volatile SeedState _state = SeedState.Pending;

        public void MarkSeeded() => _state = SeedState.Seeded;
        public void MarkFailed() => _state = SeedState.Failed;
        public bool IsSeeded => _state == SeedState.Seeded;

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_state switch
            {
                SeedState.Seeded => HealthCheckResult.Healthy("Identity seed data is ready."),
                SeedState.Failed => HealthCheckResult.Degraded("Identity seed data failed — service running without seed data. Check logs."),
                _ => HealthCheckResult.Unhealthy("Identity seed data is not yet ready."),
            });
        }
    }
}

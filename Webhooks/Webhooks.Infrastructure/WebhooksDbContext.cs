using Microsoft.EntityFrameworkCore;
using RainShineStore.Webhooks.Domain;
using RainShineStore.Webhooks.Infrastructure.EntityConfigurations;

namespace RainShineStore.Webhooks.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Webhooks.Infrastructure' project directory:
///
/// dotnet ef migrations add --startup-project ..\Webhooks.Api --context WebhooksDbContext [migration-name]
/// </remarks>
public class WebhooksDbContext(DbContextOptions<WebhooksDbContext> options) : DbContext(options)
{
    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();

    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();

    public DbSet<WebhookDeliveryLog> WebhookDeliveryLogs => Set<WebhookDeliveryLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("webhooks");

        modelBuilder.ApplyConfiguration(new WebhookEndpointEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new WebhookSubscriptionEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new WebhookDeliveryLogEntityTypeConfiguration());
    }
}

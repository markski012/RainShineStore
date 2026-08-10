using Microsoft.EntityFrameworkCore;
using RainShineStore.Delivery.Domain;
using RainShineStore.Delivery.Infrastructure.EntityConfigurations;

namespace RainShineStore.Delivery.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Delivery.Infrastructure' project directory:
///
/// dotnet ef migrations add --startup-project ..\..\RSSBEServer\Delivery.Api --context DeliveryDbContext [migration-name]
/// </remarks>
public class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : DbContext(options)
{
    public DbSet<DeliveryZone> DeliveryZones => Set<DeliveryZone>();

    public DbSet<DeliveryDriver> DeliveryDrivers => Set<DeliveryDriver>();

    public DbSet<Domain.Delivery> Deliveries => Set<Domain.Delivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("delivery");

        modelBuilder.ApplyConfiguration(new DeliveryZoneEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new DeliveryDriverEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new DeliveryEntityTypeConfiguration());
    }
}

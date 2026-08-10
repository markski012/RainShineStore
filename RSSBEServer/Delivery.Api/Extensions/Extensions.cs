using Microsoft.EntityFrameworkCore;
using RainShineStore.Delivery.Domain;
using RainShineStore.Delivery.Infrastructure;
using RainShineStore.ServiceDefaults;

namespace RainShineStore.Delivery.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<DeliveryDbContext>(options =>
        {
            options.UseSqlServer(builder.Configuration.GetConnectionString("deliverydb"));
        });
        builder.EnrichSqlServerDbContext<DeliveryDbContext>();

        builder.Services.AddMigration<DeliveryDbContext, DeliveryDbContextSeed>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<DeliveryDbContext>("database", tags: ["ready"]);

        builder.AddDefaultAuthentication();
    }
}

internal class DeliveryDbContextSeed : IDbSeeder<DeliveryDbContext>
{
    public async Task SeedAsync(DeliveryDbContext context)
    {
        if (!await context.DeliveryZones.AnyAsync())
        {
            context.DeliveryZones.Add(new DeliveryZone
            {
                Name = "Default Zone",
                Slug = "default-zone",
                Description = "Default delivery zone covering the primary service area."
            });

            await context.SaveChangesAsync();
        }
    }
}

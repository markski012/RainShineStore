using Microsoft.EntityFrameworkCore;
using RainShineStore.ServiceDefaults;
using RainShineStore.Webhooks.Infrastructure;

namespace RainShineStore.Webhooks.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<WebhooksDbContext>(options =>
        {
            options.UseSqlServer(builder.Configuration.GetConnectionString("webhooksdb"));
        });
        builder.EnrichSqlServerDbContext<WebhooksDbContext>();

        builder.Services.AddMigration<WebhooksDbContext>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<WebhooksDbContext>("database", tags: ["ready"]);

        builder.AddDefaultAuthentication();
    }
}

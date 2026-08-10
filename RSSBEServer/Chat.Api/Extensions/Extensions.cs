using Microsoft.EntityFrameworkCore;
using RainShineStore.Chat.Api.Services;
using RainShineStore.Chat.Infrastructure;
using RainShineStore.ServiceDefaults;

namespace RainShineStore.Chat.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<ChatDbContext>(options =>
        {
            options.UseSqlServer(builder.Configuration.GetConnectionString("chatdb"));
        });
        builder.EnrichSqlServerDbContext<ChatDbContext>();

        builder.Services.AddMigration<ChatDbContext>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ChatDbContext>("database", tags: ["ready"]);

        builder.Services.Configure<CoturnOptions>(builder.Configuration.GetSection("Coturn"));
        builder.Services.AddSingleton<TurnCredentialService>();

        builder.Services.AddSignalR();

        builder.AddDefaultAuthentication();
    }
}

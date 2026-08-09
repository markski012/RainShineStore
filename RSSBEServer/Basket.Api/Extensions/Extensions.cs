using RainShineStore.Basket.Api.Repositories;
using RainShineStore.Basket.Api.Services;
using RainShineStore.ServiceDefaults;
using System.Text.Json.Serialization;
using RainShineStore.EventBusRabbitMQ;
using RainShineStore.Basket.Api.IntegrationEvents.EventHandling;
using RainShineStore.Basket.Api.IntegrationEvents.Events;
using RainShineStore.EventBus.Extensions;

namespace RainShineStore.Basket.Api.Extensions
{
    public static class Extensions
    {
        public static void AddApplicationServices(this IHostApplicationBuilder builder)
        {
            builder.AddDefaultAuthentication();

            // Register Azure Redis connection service with Managed Identity
            builder.Services.AddSingleton<RedisConnectionService>();
            builder.Services.AddHealthChecks()
                .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

            builder.Services.AddSingleton<IBasketRepository, RedisBasketRepository>();

            builder.AddRabbitMQEventBus("eventbus")
                   .AddSubscription<OrderStartedIntegrationEvent, OrderStartedIntegrationEventHandler>()
                   .ConfigureJsonOptions(options => options.TypeInfoResolverChain.Add(IntegrationEventContext.Default));
        }
    }

    [JsonSerializable(typeof(OrderStartedIntegrationEvent))]
    partial class IntegrationEventContext : JsonSerializerContext
    {

    }
}

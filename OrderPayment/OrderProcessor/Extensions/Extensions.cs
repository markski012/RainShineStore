using RainShineStore.OrderProcessor.Events;
using System.Text.Json.Serialization;
using RainShineStore.EventBusRabbitMQ;
using RainShineStore.OrderProcessor.Services;
using RainShineStore.EventBus.Extensions;

namespace RainShineStore.OrderProcessor.Extensions
{
    public static class Extensions
    {
        public static void AddApplicationServices(this IHostApplicationBuilder builder)
        {
            builder.AddRabbitMQEventBus("eventbus")
                   .ConfigureJsonOptions(options => options.TypeInfoResolverChain.Add(IntegrationEventContext.Default));

            builder.Services.AddOptions<BackgroundTaskOptions>()
                .BindConfiguration(nameof(BackgroundTaskOptions));

            builder.Services.AddHostedService<GracePeriodManagerService>();
        }
    }

    [JsonSerializable(typeof(GracePeriodConfirmedIntegrationEvent))]
    partial class IntegrationEventContext : JsonSerializerContext
    {

    }
}

using RainShineStore.EventBus.Events;

namespace RainShineStore.EventBus.Abstractions;

public interface IEventBus
{
    Task PublishAsync(IntegrationEvent @event);
}

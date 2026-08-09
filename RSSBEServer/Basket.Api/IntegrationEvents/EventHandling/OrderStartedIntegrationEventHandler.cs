using RainShineStore.Basket.Api.IntegrationEvents.Events;
using RainShineStore.Basket.Api.Repositories;
using RainShineStore.EventBus.Abstractions;

namespace RainShineStore.Basket.Api.IntegrationEvents.EventHandling
{
    public class OrderStartedIntegrationEventHandler(
    IBasketRepository repository,
    ILogger<OrderStartedIntegrationEventHandler> logger) : IIntegrationEventHandler<OrderStartedIntegrationEvent>
    {
        public async Task Handle(OrderStartedIntegrationEvent @event)
        {
            logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

            await repository.DeleteBasketAsync(@event.UserId);
        }
    }
}

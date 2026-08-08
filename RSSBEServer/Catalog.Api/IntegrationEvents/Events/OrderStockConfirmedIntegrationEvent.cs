using RainShineStore.EventBus.Events;

namespace RainShineStore.Catalog.Api.IntegrationEvents.Events
{
    public record OrderStockConfirmedIntegrationEvent(int OrderId) : IntegrationEvent;
}

using RainShineStore.EventBus.Events;

namespace RainShineStore.Catalog.Api.IntegrationEvents.Events
{
    public record OrderStatusChangedToAwaitingValidationIntegrationEvent(int OrderId, IEnumerable<OrderStockItem> OrderStockItems) : IntegrationEvent;

}

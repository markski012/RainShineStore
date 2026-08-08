using RainShineStore.EventBus.Events;

namespace RainShineStore.Catalog.Api.IntegrationEvents.Events
{
    public record OrderStockRejectedIntegrationEvent(int OrderId, List<ConfirmedOrderStockItem> OrderStockItems) : IntegrationEvent;

}

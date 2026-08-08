using RainShineStore.EventBus.Events;

namespace RainShineStore.Catalog.Api.IntegrationEvents.Events
{
    public record CatalogItemDeletedIntegrationEvent(int ProductId) : IntegrationEvent;
}

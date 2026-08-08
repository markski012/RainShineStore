using RainShineStore.EventBus.Events;

namespace RainShineStore.Catalog.Api.IntegrationEvents.Events
{
    public record CatalogItemCreatedIntegrationEvent(
     int ProductId,
     string Name,
     string Description,
     decimal Price,
     decimal? SalePrice,
     bool IsOnSale,
     string? PictureUrl,
     int CatalogTypeId,
     int CatalogBrandId,
     int AvailableStock,
     int RestockThreshold,
     DateTime DateAdded,
     int OrderCount) : IntegrationEvent;
}

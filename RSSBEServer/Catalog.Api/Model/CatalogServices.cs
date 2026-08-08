using Microsoft.Extensions.Options;
using RainShineStore.Catalog.Api.Apis;
using RainShineStore.Catalog.Api.Infrastructure;
using RainShineStore.Catalog.Api.IntegrationEvents;
using RainShineStore.Catalog.Api.Services;

namespace RainShineStore.Catalog.Api.Model
{
    public class CatalogServices(
    CatalogContext context,
    ICatalogAI catalogAI,
    IOptions<CatalogOptions> options,
    ILogger<CatalogServices> logger,
    ICatalogIntegrationEventService eventService,
    ICatalogPictureService pictureService)
    {
        public CatalogContext Context { get; } = context;
        public ICatalogAI CatalogAI { get; } = catalogAI;
        public IOptions<CatalogOptions> Options { get; } = options;
        public ILogger<CatalogServices> Logger { get; } = logger;
        public ICatalogIntegrationEventService EventService { get; } = eventService;
        public ICatalogPictureService PictureService { get; } = pictureService;
    };
}

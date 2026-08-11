using System.Text.Json.Serialization;

namespace RainShineStoreMobile.Services.Catalog;

// Mirrors RainShineStore.Catalog.Api.Model.CatalogItem's public shape, trimmed
// to the fields the mobile app actually displays.
public sealed class CatalogItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? PictureUrl { get; set; }
    public int AvailableStock { get; set; }
    public decimal? SalePrice { get; set; }
    public bool IsOnSale { get; set; }
}

// Mirrors RainShineStore.Catalog.Api.Model.PaginatedItems<T>.
public sealed class PaginatedItemsDto<T>
{
    [JsonPropertyName("pageIndex")]
    public int PageIndex { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    [JsonPropertyName("count")]
    public long Count { get; set; }

    [JsonPropertyName("data")]
    public List<T> Data { get; set; } = [];
}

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

    /// <summary>True while there are more pages beyond this one, i.e. (PageIndex + 1) * PageSize &lt; Count.</summary>
    [JsonIgnore]
    public bool HasMore => (long)(PageIndex + 1) * PageSize < Count;
}

// Mirrors RainShineStore.Catalog.Api.Model.CatalogType.
public sealed class CatalogTypeDto
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
}

// Mirrors RainShineStore.Catalog.Api.Model.CatalogBrand.
public sealed class CatalogBrandDto
{
    public int Id { get; set; }
    public string Brand { get; set; } = string.Empty;
}

// Mirrors RainShineStore.Catalog.Api.Model.ProductReview.
public sealed class ProductReviewDto
{
    public int Id { get; set; }
    public int CatalogItemId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    /// <summary>Rating from 1 (lowest) to 5 (highest).</summary>
    public int Rating { get; set; }

    public DateTime CreatedAt { get; set; }
}

// Mirrors RainShineStore.Catalog.Api.Apis.ReviewSummary.
public sealed class ReviewSummaryDto
{
    public int CatalogItemId { get; set; }
    public int TotalReviews { get; set; }
    public double AverageRating { get; set; }
    public Dictionary<int, int> RatingCounts { get; set; } = [];
}

// Mirrors RainShineStore.Catalog.Api.Apis.SubmitReviewRequest.
public sealed class SubmitReviewRequestDto
{
    public string ReviewerName { get; set; } = string.Empty;
    public string? ReviewerEmail { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int Rating { get; set; }
}

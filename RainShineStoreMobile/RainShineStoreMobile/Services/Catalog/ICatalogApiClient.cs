namespace RainShineStoreMobile.Services.Catalog;

public interface ICatalogApiClient
{
    /// <summary>Browsing the catalog is anonymous (no [Authorize] on Catalog.Api's GET endpoints).</summary>
    Task<PaginatedItemsDto<CatalogItemDto>> GetItemsAsync(int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    Task<PaginatedItemsDto<CatalogItemDto>> SearchByNameAsync(string name, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    Task<CatalogItemDto?> GetItemByIdAsync(int id, CancellationToken ct = default);

    // ── Filtering (catalog type / brand) ────────────────────────────────────
    Task<IReadOnlyList<CatalogTypeDto>> GetCatalogTypesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<CatalogBrandDto>> GetCatalogBrandsAsync(CancellationToken ct = default);

    /// <summary>brandId is optional — pass null to filter by type only across all brands.</summary>
    Task<PaginatedItemsDto<CatalogItemDto>> GetItemsByTypeAndBrandAsync(int typeId, int? brandId = null, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    // ── Ratings / reviews ────────────────────────────────────────────────────
    /// <summary>
    /// Rating is intentionally not returned on list endpoints (Catalog.Api has no
    /// batched summary endpoint), so this is only called for a single item's detail
    /// page — calling it per row in a list would cause an N+1 request pattern.
    /// </summary>
    Task<ReviewSummaryDto?> GetItemReviewSummaryAsync(int itemId, CancellationToken ct = default);

    Task<PaginatedItemsDto<ProductReviewDto>> GetItemReviewsAsync(int itemId, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    Task<ProductReviewDto> SubmitItemReviewAsync(int itemId, SubmitReviewRequestDto request, CancellationToken ct = default);
}

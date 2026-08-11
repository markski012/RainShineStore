namespace RainShineStoreMobile.Services.Catalog;

public interface ICatalogApiClient
{
    /// <summary>Browsing the catalog is anonymous (no [Authorize] on Catalog.Api's GET endpoints).</summary>
    Task<IReadOnlyList<CatalogItemDto>> GetItemsAsync(int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    Task<IReadOnlyList<CatalogItemDto>> SearchByNameAsync(string name, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default);

    Task<CatalogItemDto?> GetItemByIdAsync(int id, CancellationToken ct = default);
}

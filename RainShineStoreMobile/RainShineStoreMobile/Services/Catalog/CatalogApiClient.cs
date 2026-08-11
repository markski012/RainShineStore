using System.Net;
using System.Net.Http.Json;

namespace RainShineStoreMobile.Services.Catalog;

/// <summary>
/// Talks to Catalog.Api through GatewayService.Api's YARP routes
/// ("/api/catalog/..." - see GatewayService.Api's appsettings.json ReverseProxy
/// config), using the api-version query string the gateway's routes require.
/// </summary>
public sealed class CatalogApiClient : ICatalogApiClient
{
    private readonly HttpClient _httpClient;

    public CatalogApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<CatalogItemDto>> GetItemsAsync(int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        var result = await _httpClient.GetFromJsonAsync<PaginatedItemsDto<CatalogItemDto>>(url, ct);
        return result?.Data ?? [];
    }

    public async Task<IReadOnlyList<CatalogItemDto>> SearchByNameAsync(string name, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/by/{Uri.EscapeDataString(name)}?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        var result = await _httpClient.GetFromJsonAsync<PaginatedItemsDto<CatalogItemDto>>(url, ct);
        return result?.Data ?? [];
    }

    public async Task<CatalogItemDto?> GetItemByIdAsync(int id, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/{id}?api-version=1.0";
        var response = await _httpClient.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CatalogItemDto>(cancellationToken: ct);
    }
}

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

    public async Task<PaginatedItemsDto<CatalogItemDto>> GetItemsAsync(int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        return await _httpClient.GetFromJsonAsync<PaginatedItemsDto<CatalogItemDto>>(url, ct)
            ?? new PaginatedItemsDto<CatalogItemDto>();
    }

    public async Task<PaginatedItemsDto<CatalogItemDto>> SearchByNameAsync(string name, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/by/{Uri.EscapeDataString(name)}?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        return await _httpClient.GetFromJsonAsync<PaginatedItemsDto<CatalogItemDto>>(url, ct)
            ?? new PaginatedItemsDto<CatalogItemDto>();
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

    public async Task<IReadOnlyList<CatalogTypeDto>> GetCatalogTypesAsync(CancellationToken ct = default)
    {
        var url = "/api/catalog/catalogtypes?api-version=1.0";
        var result = await _httpClient.GetFromJsonAsync<List<CatalogTypeDto>>(url, ct);
        return result ?? [];
    }

    public async Task<IReadOnlyList<CatalogBrandDto>> GetCatalogBrandsAsync(CancellationToken ct = default)
    {
        var url = "/api/catalog/catalogbrands?api-version=1.0";
        var result = await _httpClient.GetFromJsonAsync<List<CatalogBrandDto>>(url, ct);
        return result ?? [];
    }

    public async Task<PaginatedItemsDto<CatalogItemDto>> GetItemsByTypeAndBrandAsync(int typeId, int? brandId = null, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = brandId is null
            ? $"/api/catalog/items/type/{typeId}/brand?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0"
            : $"/api/catalog/items/type/{typeId}/brand/{brandId}?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        return await _httpClient.GetFromJsonAsync<PaginatedItemsDto<CatalogItemDto>>(url, ct)
            ?? new PaginatedItemsDto<CatalogItemDto>();
    }

    public async Task<ReviewSummaryDto?> GetItemReviewSummaryAsync(int itemId, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/{itemId}/reviews/summary?api-version=1.0";
        var response = await _httpClient.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ReviewSummaryDto>(cancellationToken: ct);
    }

    public async Task<PaginatedItemsDto<ProductReviewDto>> GetItemReviewsAsync(int itemId, int pageIndex = 0, int pageSize = 20, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/{itemId}/reviews?pageIndex={pageIndex}&pageSize={pageSize}&api-version=1.0";
        var response = await _httpClient.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new PaginatedItemsDto<ProductReviewDto>();
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PaginatedItemsDto<ProductReviewDto>>(cancellationToken: ct)
            ?? new PaginatedItemsDto<ProductReviewDto>();
    }

    public async Task<ProductReviewDto> SubmitItemReviewAsync(int itemId, SubmitReviewRequestDto request, CancellationToken ct = default)
    {
        var url = $"/api/catalog/items/{itemId}/reviews?api-version=1.0";
        var response = await _httpClient.PostAsJsonAsync(url, request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductReviewDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty response when submitting a review.");
    }
}

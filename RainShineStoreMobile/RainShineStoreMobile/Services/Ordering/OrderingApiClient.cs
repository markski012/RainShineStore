using System.Net;
using System.Net.Http.Json;

namespace RainShineStoreMobile.Services.Ordering;

/// <summary>
/// Talks to Ordering.Api through GatewayService.Api's YARP routes
/// ("/api/orders/..."). Requires an authenticated request bearing the
/// "orders" scope (see AuthorizationMessageHandler).
/// </summary>
public sealed class OrderingApiClient : IOrderingApiClient
{
    private readonly HttpClient _httpClient;

    public OrderingApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetMyOrdersAsync(CancellationToken ct = default)
    {
        var result = await _httpClient.GetFromJsonAsync<List<OrderSummaryDto>>("/api/orders?api-version=1.0", ct);
        return result ?? [];
    }

    public async Task<OrderDto?> GetOrderAsync(int orderId, CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync($"/api/orders/{orderId}?api-version=1.0", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken: ct);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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

    public async Task<IReadOnlyList<CardTypeDto>> GetCardTypesAsync(CancellationToken ct = default)
    {
        var result = await _httpClient.GetFromJsonAsync<List<CardTypeDto>>("/api/orders/cardtypes?api-version=1.0", ct);
        return result ?? [];
    }

    public async Task<int> CreateOrderAsync(CreateOrderRequestDto request, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/orders?api-version=1.0")
        {
            Content = JsonContent.Create(request),
        };
        message.Headers.Add("x-requestid", Guid.NewGuid().ToString());
        // Ordering.Api's CreateOrderAsync verifies a Google reCAPTCHA v3 token before
        // accepting the order (see RecaptchaService.VerifyAsync). The mobile client has
        // no in-app reCAPTCHA v3 SDK (it's a browser-only JS challenge), so this sends an
        // empty token - identical to how the request behaves for the web client whenever
        // "Captcha:SecretKey" isn't configured server-side. If CAPTCHA is enforced in a
        // given environment, order creation will be rejected until either a mobile-
        // compatible verification path is added or the server disables the check for
        // trusted mobile clients (tracked as a known follow-up, see plan.md).
        message.Headers.Add("x-recaptcha-token", string.Empty);

        var response = await _httpClient.SendAsync(message, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Order creation failed ({(int)response.StatusCode}): {body}");
        }

        return int.Parse(body);
    }

    public async Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(int orderId, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/payment/create-intent?api-version=1.0", new { OrderId = orderId }, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Couldn't start payment ({(int)response.StatusCode}): {body}");
        }

        return JsonSerializer.Deserialize<PaymentIntentResponseDto>(body, JsonOptions)!;
    }

    public async Task<PaymentConfigDto> GetPaymentConfigAsync(CancellationToken ct = default)
    {
        var result = await _httpClient.GetFromJsonAsync<PaymentConfigDto>("/api/payment/config?api-version=1.0", ct);
        return result ?? new PaymentConfigDto();
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}

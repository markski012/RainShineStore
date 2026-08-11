namespace RainShineStoreMobile.Services.Ordering;

public interface IOrderingApiClient
{
    /// <summary>Requires the "orders" scope and an authenticated user (Ordering.Api resolves the buyer from the access token).</summary>
    Task<IReadOnlyList<OrderSummaryDto>> GetMyOrdersAsync(CancellationToken ct = default);

    Task<OrderDto?> GetOrderAsync(int orderId, CancellationToken ct = default);

    Task<IReadOnlyList<CardTypeDto>> GetCardTypesAsync(CancellationToken ct = default);

    /// <summary>Creates the order and returns the new order number.</summary>
    Task<int> CreateOrderAsync(CreateOrderRequestDto request, CancellationToken ct = default);

    Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(int orderId, CancellationToken ct = default);

    Task<PaymentConfigDto> GetPaymentConfigAsync(CancellationToken ct = default);
}

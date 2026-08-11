namespace RainShineStoreMobile.Services.Ordering;

// Mirrors RainShineStore.Ordering.Api.Application.Queries.OrderSummary / Order.
public sealed class OrderSummaryDto
{
    public int OrderNumber { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public double Total { get; set; }
    public string? BuyerName { get; set; }
    public int ItemCount { get; set; }
}

public sealed class OrderItemDto
{
    public string ProductName { get; set; } = string.Empty;
    public int Units { get; set; }
    public double UnitPrice { get; set; }
    public string? PictureUrl { get; set; }
}

public sealed class OrderDto
{
    public int OrderNumber { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zipcode { get; set; }
    public string? Country { get; set; }
    public string? BuyerName { get; set; }
    public List<OrderItemDto> OrderItems { get; set; } = [];
    public decimal Total { get; set; }
}

// Mirrors RainShineStore.Ordering.Api.Application.Queries.CardType.
public sealed class CardTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Mirrors the basket line items nested in Ordering.Api's CreateOrderRequest.
public sealed class CreateOrderItemDto
{
    public string? Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal OldUnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? PictureUrl { get; set; }
}

// Mirrors RainShineStore.Ordering.Api.Apis.CreateOrderRequest. Ordering.Api's order
// creation flow predates the Stripe payment integration and still requires
// placeholder "card" fields even though the actual charge happens afterwards via
// POST /api/payment/create-intent - the mobile client fills these with a fixed
// non-functional placeholder (see CheckoutPage) rather than collecting real card
// details, since payment itself is handled by Stripe, not this endpoint.
public sealed class CreateOrderRequestDto
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;
    public string CardHolderName { get; set; } = string.Empty;
    public DateTime CardExpiration { get; set; }
    public string CardSecurityNumber { get; set; } = string.Empty;
    public int CardTypeId { get; set; }
    public string Buyer { get; set; } = string.Empty;
    public List<CreateOrderItemDto> Items { get; set; } = [];
}

// Mirrors RainShineStore.Ordering.Api.Apis.PaymentIntentResponse.
public sealed class PaymentIntentResponseDto
{
    public string PaymentIntentId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string PublishableKey { get; set; } = string.Empty;
}

// Mirrors RainShineStore.Ordering.Api.Apis.PaymentConfig.
public sealed class PaymentConfigDto
{
    public string PublishableKey { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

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

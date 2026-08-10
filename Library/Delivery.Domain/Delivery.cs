namespace RainShineStore.Delivery.Domain;

public enum DeliveryStatus
{
    Pending = 0,
    Assigned = 1,
    InTransit = 2,
    Delivered = 3,
    Failed = 4,
    Cancelled = 5,
}

/// <summary>
/// A single delivery fulfilment for an order placed in the Ordering microservice.
/// Many deliveries belong to one <see cref="DeliveryDriver"/> (many-to-one).
/// </summary>
/// <remarks>
/// <see cref="OrderId"/> references an order in the Ordering microservice's own database
/// (cross-service boundary), so it is stored as a plain value, not an EF Core foreign key.
/// </remarks>
public class Delivery
{
    public int Id { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "ord-10423-delivery".</summary>
    public required string Slug { get; set; }

    public int OrderId { get; set; }

    public int? DriverId { get; set; }

    public DeliveryDriver? Driver { get; set; }

    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;

    public required string PickupAddress { get; set; }

    public required string DropoffAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? AssignedAt { get; set; }

    public DateTime? DeliveredAt { get; set; }
}

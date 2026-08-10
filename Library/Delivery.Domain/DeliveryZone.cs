namespace RainShineStore.Delivery.Domain;

/// <summary>
/// A geographic service area that delivery drivers are assigned to.
/// One zone has many <see cref="DeliveryDriver"/> records (one-to-many).
/// </summary>
public class DeliveryZone
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "downtown-north".</summary>
    public required string Slug { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DeliveryDriver> Drivers { get; set; } = new List<DeliveryDriver>();
}

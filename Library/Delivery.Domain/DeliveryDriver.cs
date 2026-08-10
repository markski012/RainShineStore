namespace RainShineStore.Delivery.Domain;

/// <summary>
/// A driver who fulfils deliveries. Many drivers belong to one <see cref="DeliveryZone"/>
/// (many-to-one), and one driver can have many <see cref="Delivery"/> records (one-to-many).
/// </summary>
public class DeliveryDriver
{
    public int Id { get; set; }

    public required string FullName { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "john-smith".</summary>
    public required string Slug { get; set; }

    public required string Email { get; set; }

    public string? Phone { get; set; }

    public string? VehiclePlate { get; set; }

    public int ZoneId { get; set; }

    public DeliveryZone? Zone { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
}

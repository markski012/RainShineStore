namespace RainShineStore.Webhooks.Domain;

/// <summary>
/// A subscription to a single event type for a given <see cref="WebhookEndpoint"/>.
/// Many subscriptions belong to one endpoint (many-to-one), and one subscription can have
/// many <see cref="WebhookDeliveryLog"/> entries (one-to-many).
/// </summary>
public class WebhookSubscription
{
    public int Id { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "acme-inc-orders-order-created".</summary>
    public required string Slug { get; set; }

    public int EndpointId { get; set; }

    public WebhookEndpoint? Endpoint { get; set; }

    public required string EventType { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WebhookDeliveryLog> DeliveryLogs { get; set; } = new List<WebhookDeliveryLog>();
}

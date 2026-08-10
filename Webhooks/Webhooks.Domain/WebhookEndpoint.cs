namespace RainShineStore.Webhooks.Domain;

/// <summary>
/// A registered callback destination for outbound webhook notifications.
/// One endpoint has many <see cref="WebhookSubscription"/> records (one-to-many).
/// </summary>
public class WebhookEndpoint
{
    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>URL-friendly unique identifier, e.g. "acme-inc-orders".</summary>
    public required string Slug { get; set; }

    public required string CallbackUrl { get; set; }

    public required string Secret { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WebhookSubscription> Subscriptions { get; set; } = new List<WebhookSubscription>();
}

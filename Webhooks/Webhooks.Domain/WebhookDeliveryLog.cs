namespace RainShineStore.Webhooks.Domain;

/// <summary>
/// An immutable record of a single webhook delivery attempt.
/// Many delivery logs belong to one <see cref="WebhookSubscription"/> (many-to-one).
/// </summary>
public class WebhookDeliveryLog
{
    public long Id { get; set; }

    public int SubscriptionId { get; set; }

    public WebhookSubscription? Subscription { get; set; }

    public required string Payload { get; set; }

    public int? ResponseStatusCode { get; set; }

    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}

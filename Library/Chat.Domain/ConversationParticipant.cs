namespace RainShineStore.Chat.Domain;

public class ConversationParticipant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ConversationId { get; set; }

    public Conversation? Conversation { get; set; }

    /// <summary>
    /// The "sub" claim (user id) from the Identity service JWT.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    /// <summary>
    /// True for the support agent side of a CustomerSupport conversation.
    /// </summary>
    public bool IsSupportAgent { get; set; }

    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

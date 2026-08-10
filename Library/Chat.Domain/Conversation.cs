namespace RainShineStore.Chat.Domain;

public enum ConversationKind
{
    CustomerToCustomer = 0,
    CustomerSupport = 1
}

public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public ConversationKind Kind { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ClosedAtUtc { get; set; }

    public List<ConversationParticipant> Participants { get; set; } = [];

    public List<ChatMessage> Messages { get; set; } = [];
}

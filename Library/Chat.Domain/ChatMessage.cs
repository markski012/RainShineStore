namespace RainShineStore.Chat.Domain;

public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ConversationId { get; set; }

    public Conversation? Conversation { get; set; }

    public string SenderUserId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// True if this message was actually delivered peer-to-peer over the WebRTC
    /// data channel and only persisted here for history; false if it had to be
    /// relayed through the server (one side offline / P2P connection not yet
    /// established / TURN relay unavailable).
    /// </summary>
    public bool DeliveredPeerToPeer { get; set; }
}

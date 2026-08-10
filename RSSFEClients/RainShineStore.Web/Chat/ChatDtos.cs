namespace RainShineStore.Web.Chat;

public record IceServerCredentialDto(string[] Urls, string Username, string Credential, int TtlSeconds);

public record ChatMessageDto(Guid Id, string SenderUserId, string Body, DateTimeOffset SentAtUtc, bool DeliveredPeerToPeer);

public record CreateConversationRequest(int Kind, string OtherUserId, string? OtherUserDisplayName);

public record ConversationSummaryDto(Guid Id, int Kind, DateTimeOffset CreatedAtUtc, IEnumerable<string> ParticipantUserIds);

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Chat.Domain;
using RainShineStore.Chat.Infrastructure;

namespace RainShineStore.Chat.Api.Hubs;

/// <summary>
/// Signaling + fallback relay hub for the peer-to-peer WebRTC chat feature.
/// Two flows:
///  1. WebRTC signaling (SendSignal): relays SDP offer/answer/ICE candidates so
///     two clients can establish a direct RTCPeerConnection data channel.
///  2. Message relay (SendMessage): every chat message is also sent through the
///     hub so it is persisted (chat history, support review) and so delivery
///     still works if the P2P data channel hasn't connected yet or the peer is
///     offline. Clients mark DeliveredPeerToPeer=true when the P2P channel is
///     used and the hub relay is only needed for history, not delivery.
/// </summary>
[Authorize]
public class ChatHub(ChatDbContext dbContext) : Hub
{
    private string UserId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new HubException("Missing user identity.");

    public async Task JoinConversation(Guid conversationId)
    {
        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(p => p.ConversationId == conversationId && p.UserId == UserId);

        if (!isParticipant)
        {
            throw new HubException("Not a participant of this conversation.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(conversationId));
        await Clients.OthersInGroup(GroupName(conversationId))
            .SendAsync("PeerJoined", conversationId, UserId);
    }

    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(conversationId));
        await Clients.OthersInGroup(GroupName(conversationId))
            .SendAsync("PeerLeft", conversationId, UserId);
    }

    /// <summary>
    /// Relays a WebRTC signaling payload (offer/answer/ice-candidate) to the other
    /// participant(s) of the conversation. The payload is opaque JSON produced by
    /// the browser's RTCPeerConnection APIs — the server never inspects it.
    /// </summary>
    public async Task SendSignal(Guid conversationId, string type, string payloadJson)
    {
        await Clients.OthersInGroup(GroupName(conversationId))
            .SendAsync("ReceiveSignal", conversationId, UserId, type, payloadJson);
    }

    /// <summary>
    /// Sends a text chat message. Always persisted for history; relayed live to
    /// other participants currently connected to the hub group.
    /// </summary>
    public async Task SendMessage(Guid conversationId, string body, bool deliveredPeerToPeer)
    {
        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(p => p.ConversationId == conversationId && p.UserId == UserId);

        if (!isParticipant)
        {
            throw new HubException("Not a participant of this conversation.");
        }

        var message = new ChatMessage
        {
            ConversationId = conversationId,
            SenderUserId = UserId,
            Body = body,
            DeliveredPeerToPeer = deliveredPeerToPeer,
        };

        dbContext.ChatMessages.Add(message);
        await dbContext.SaveChangesAsync();

        await Clients.OthersInGroup(GroupName(conversationId))
            .SendAsync("ReceiveMessage", conversationId, message.Id, UserId, body, message.SentAtUtc);
    }

    private static string GroupName(Guid conversationId) => $"conversation:{conversationId}";
}

using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Chat.Domain;
using RainShineStore.Chat.Infrastructure;

namespace RainShineStore.Chat.Api.Controllers;

public record CreateConversationRequest(ConversationKind Kind, string OtherUserId, string? OtherUserDisplayName);

public record ConversationSummary(Guid Id, ConversationKind Kind, DateTimeOffset CreatedAtUtc, IEnumerable<string> ParticipantUserIds);

public record ChatMessageDto(Guid Id, string SenderUserId, string Body, DateTimeOffset SentAtUtc, bool DeliveredPeerToPeer);

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/chat/conversations")]
public class ConversationsController(ChatDbContext dbContext) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Missing user identity.");

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ConversationSummary>>> GetMyConversations(CancellationToken cancellationToken)
    {
        var conversations = await dbContext.Conversations
            .Where(c => c.Participants.Any(p => p.UserId == UserId))
            .Include(c => c.Participants)
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new ConversationSummary(
                c.Id,
                c.Kind,
                c.CreatedAtUtc,
                c.Participants.Select(p => p.UserId)))
            .ToListAsync(cancellationToken);

        return Ok(conversations);
    }

    [HttpPost]
    public async Task<ActionResult<ConversationSummary>> CreateConversation(
        [FromBody] CreateConversationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.OtherUserId))
        {
            return BadRequest("OtherUserId is required.");
        }

        var conversation = new Conversation
        {
            Kind = request.Kind,
            Participants =
            [
                new ConversationParticipant { UserId = UserId },
                new ConversationParticipant
                {
                    UserId = request.OtherUserId,
                    DisplayName = request.OtherUserDisplayName,
                    IsSupportAgent = request.Kind == ConversationKind.CustomerSupport,
                },
            ],
        };

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetHistory), new { conversationId = conversation.Id },
            new ConversationSummary(conversation.Id, conversation.Kind, conversation.CreatedAtUtc,
                conversation.Participants.Select(p => p.UserId)));
    }

    [HttpGet("{conversationId:guid}/messages")]
    public async Task<ActionResult<IEnumerable<ChatMessageDto>>> GetHistory(
        Guid conversationId, CancellationToken cancellationToken)
    {
        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(p => p.ConversationId == conversationId && p.UserId == UserId, cancellationToken);

        if (!isParticipant)
        {
            return Forbid();
        }

        var messages = await dbContext.ChatMessages
            .Where(m => m.ConversationId == conversationId)
            .AsNoTracking()
            .OrderBy(m => m.SentAtUtc)
            .Select(m => new ChatMessageDto(m.Id, m.SenderUserId, m.Body, m.SentAtUtc, m.DeliveredPeerToPeer))
            .ToListAsync(cancellationToken);

        return Ok(messages);
    }
}

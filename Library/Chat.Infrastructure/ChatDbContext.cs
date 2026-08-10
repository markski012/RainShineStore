using Microsoft.EntityFrameworkCore;
using RainShineStore.Chat.Domain;
using RainShineStore.Chat.Infrastructure.EntityConfigurations;

namespace RainShineStore.Chat.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Chat.Infrastructure' project directory:
///
/// dotnet ef migrations add --startup-project ..\..\RSSBEServer\Chat.Api --context ChatDbContext [migration-name]
/// </remarks>
public class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
{
    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("chat");

        modelBuilder.ApplyConfiguration(new ConversationEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new ConversationParticipantEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new ChatMessageEntityTypeConfiguration());
    }
}

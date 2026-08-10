using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Chat.Domain;

namespace RainShineStore.Chat.Infrastructure.EntityConfigurations;

class ChatMessageEntityTypeConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.SenderUserId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(m => m.Body)
            .IsRequired()
            .HasMaxLength(4000);

        builder.HasIndex(m => new { m.ConversationId, m.SentAtUtc });
    }
}

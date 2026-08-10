using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Chat.Domain;

namespace RainShineStore.Chat.Infrastructure.EntityConfigurations;

class ConversationParticipantEntityTypeConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.ToTable("ConversationParticipants");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.UserId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.DisplayName)
            .HasMaxLength(200);

        builder.HasIndex(p => new { p.ConversationId, p.UserId })
            .IsUnique();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Webhooks.Domain;

namespace RainShineStore.Webhooks.Infrastructure.EntityConfigurations;

class WebhookSubscriptionEntityTypeConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> builder)
    {
        builder.ToTable("WebhookSubscriptions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Slug)
            .IsRequired()
            .HasMaxLength(220);

        builder.HasIndex(s => s.Slug)
            .IsUnique();

        builder.Property(s => s.EventType)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(s => new { s.EndpointId, s.EventType })
            .IsUnique();

        // Many WebhookSubscriptions belong to one WebhookEndpoint.
        builder.HasOne(s => s.Endpoint)
            .WithMany(e => e.Subscriptions)
            .HasForeignKey(s => s.EndpointId)
            .OnDelete(DeleteBehavior.Cascade);

        // One WebhookSubscription has many WebhookDeliveryLogs.
        builder.HasMany(s => s.DeliveryLogs)
            .WithOne(l => l.Subscription)
            .HasForeignKey(l => l.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

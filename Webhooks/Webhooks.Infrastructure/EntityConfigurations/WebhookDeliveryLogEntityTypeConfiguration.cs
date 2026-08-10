using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Webhooks.Domain;

namespace RainShineStore.Webhooks.Infrastructure.EntityConfigurations;

class WebhookDeliveryLogEntityTypeConfiguration : IEntityTypeConfiguration<WebhookDeliveryLog>
{
    public void Configure(EntityTypeBuilder<WebhookDeliveryLog> builder)
    {
        builder.ToTable("WebhookDeliveryLogs");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Payload)
            .IsRequired();

        builder.Property(l => l.ErrorMessage)
            .HasMaxLength(2000);

        // Many WebhookDeliveryLogs belong to one WebhookSubscription.
        builder.HasOne(l => l.Subscription)
            .WithMany(s => s.DeliveryLogs)
            .HasForeignKey(l => l.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

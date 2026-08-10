using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Webhooks.Domain;

namespace RainShineStore.Webhooks.Infrastructure.EntityConfigurations;

class WebhookEndpointEntityTypeConfiguration : IEntityTypeConfiguration<WebhookEndpoint>
{
    public void Configure(EntityTypeBuilder<WebhookEndpoint> builder)
    {
        builder.ToTable("WebhookEndpoints");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Slug)
            .IsRequired()
            .HasMaxLength(220);

        builder.HasIndex(e => e.Slug)
            .IsUnique();

        builder.Property(e => e.CallbackUrl)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(e => e.Secret)
            .IsRequired()
            .HasMaxLength(200);

        // One WebhookEndpoint has many WebhookSubscriptions.
        builder.HasMany(e => e.Subscriptions)
            .WithOne(s => s.Endpoint)
            .HasForeignKey(s => s.EndpointId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Delivery.Domain;

namespace RainShineStore.Delivery.Infrastructure.EntityConfigurations;

class DeliveryZoneEntityTypeConfiguration : IEntityTypeConfiguration<DeliveryZone>
{
    public void Configure(EntityTypeBuilder<DeliveryZone> builder)
    {
        builder.ToTable("DeliveryZones");

        builder.HasKey(z => z.Id);

        builder.Property(z => z.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(z => z.Slug)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(z => z.Slug)
            .IsUnique();

        builder.Property(z => z.Description)
            .HasMaxLength(500);

        // One DeliveryZone has many DeliveryDrivers.
        builder.HasMany(z => z.Drivers)
            .WithOne(d => d.Zone)
            .HasForeignKey(d => d.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

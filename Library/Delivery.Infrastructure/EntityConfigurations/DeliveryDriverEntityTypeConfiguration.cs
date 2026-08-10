using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Delivery.Domain;

namespace RainShineStore.Delivery.Infrastructure.EntityConfigurations;

class DeliveryDriverEntityTypeConfiguration : IEntityTypeConfiguration<DeliveryDriver>
{
    public void Configure(EntityTypeBuilder<DeliveryDriver> builder)
    {
        builder.ToTable("DeliveryDrivers");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.FullName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.Slug)
            .IsRequired()
            .HasMaxLength(220);

        builder.HasIndex(d => d.Slug)
            .IsUnique();

        builder.Property(d => d.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(d => d.Email)
            .IsUnique();

        builder.Property(d => d.Phone)
            .HasMaxLength(30);

        builder.Property(d => d.VehiclePlate)
            .HasMaxLength(20);

        // Many DeliveryDrivers belong to one DeliveryZone.
        builder.HasOne(d => d.Zone)
            .WithMany(z => z.Drivers)
            .HasForeignKey(d => d.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        // One DeliveryDriver has many Deliveries.
        builder.HasMany(d => d.Deliveries)
            .WithOne(x => x.Driver)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

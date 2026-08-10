using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Delivery.Domain;

namespace RainShineStore.Delivery.Infrastructure.EntityConfigurations;

class DeliveryEntityTypeConfiguration : IEntityTypeConfiguration<Domain.Delivery>
{
    public void Configure(EntityTypeBuilder<Domain.Delivery> builder)
    {
        builder.ToTable("Deliveries");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Slug)
            .IsRequired()
            .HasMaxLength(220);

        builder.HasIndex(d => d.Slug)
            .IsUnique();

        builder.HasIndex(d => d.OrderId);

        builder.Property(d => d.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(d => d.PickupAddress)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(d => d.DropoffAddress)
            .IsRequired()
            .HasMaxLength(500);

        // Many Deliveries belong to one DeliveryDriver (nullable — unassigned deliveries).
        builder.HasOne(d => d.Driver)
            .WithMany(driver => driver.Deliveries)
            .HasForeignKey(d => d.DriverId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Infrastructure.EntityConfigurations
{
    class OrderEntityTypeConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> orderConfiguration)
        {
            orderConfiguration.ToTable("orders");

            orderConfiguration.Ignore(b => b.DomainEvents);

            SqlServerPropertyBuilderExtensions.UseHiLo(
                orderConfiguration.Property(o => o.Id),
                "orderseq");

            orderConfiguration.Property(o => o.TrackingNumber)
                .HasMaxLength(20)
                .IsRequired();

            //Address value object persisted as owned entity type supported since EF Core 2.0
            orderConfiguration
                .OwnsOne(o => o.Address);

            orderConfiguration
                .Property(o => o.OrderStatus)
                .HasConversion<string>()
                .HasMaxLength(30);

            orderConfiguration
                .Property(o => o.PaymentId)
                .HasColumnName("PaymentMethodId");

            orderConfiguration.HasOne<PaymentMethod>()
                .WithMany()
                .HasForeignKey(o => o.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            orderConfiguration.HasOne(o => o.Buyer)
                .WithMany()
                .HasForeignKey(o => o.BuyerId);
        }
    }
}

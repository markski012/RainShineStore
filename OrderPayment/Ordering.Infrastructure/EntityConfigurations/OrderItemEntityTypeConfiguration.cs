using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Infrastructure.EntityConfigurations
{
    class OrderItemEntityTypeConfiguration
    : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> orderItemConfiguration)
        {
            orderItemConfiguration.ToTable("orderItems");

            orderItemConfiguration.Ignore(b => b.DomainEvents);

            SqlServerPropertyBuilderExtensions.UseHiLo(
                orderItemConfiguration.Property(o => o.Id),
                "orderitemseq");

            orderItemConfiguration.Property<int>("OrderId");
        }
    }
}

using MediatR;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Domain.Events
{
    public class OrderShippedDomainEvent : INotification
    {
        public Order Order { get; }

        public OrderShippedDomainEvent(Order order)
        {
            Order = order;
        }
    }

}

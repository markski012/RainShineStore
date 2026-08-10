using MediatR;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Domain.Events
{
    public class OrderCancelledDomainEvent : INotification
    {
        public Order Order { get; }

        public OrderCancelledDomainEvent(Order order)
        {
            Order = order;
        }
    }
}

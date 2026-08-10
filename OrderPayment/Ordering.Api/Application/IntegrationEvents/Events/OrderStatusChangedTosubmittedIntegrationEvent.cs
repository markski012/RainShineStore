using RainShineStore.EventBus.Events;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace RainShineStore.Ordering.Api.Application.IntegrationEvents.Events
{
    public record OrderStatusChangedToSubmittedIntegrationEvent : IntegrationEvent
    {
        public int OrderId { get; }
        public OrderStatus OrderStatus { get; }
        public string BuyerName { get; }
        public string BuyerIdentityGuid { get; }

        public OrderStatusChangedToSubmittedIntegrationEvent(
            int orderId, OrderStatus orderStatus, string buyerName, string buyerIdentityGuid)
        {
            OrderId = orderId;
            OrderStatus = orderStatus;
            BuyerName = buyerName;
            BuyerIdentityGuid = buyerIdentityGuid;
        }
    }
}

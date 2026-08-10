using RainShineStore.EventBus.Events;

namespace RainShineStore.PaymentProcessor.IntegrationEvents.Events
{
    public record OrderStatusChangedToStockConfirmedIntegrationEvent(int OrderId) : IntegrationEvent;
}

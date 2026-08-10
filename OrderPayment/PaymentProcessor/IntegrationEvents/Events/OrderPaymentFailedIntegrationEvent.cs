using RainShineStore.EventBus.Events;

namespace RainShineStore.PaymentProcessor.IntegrationEvents.Events
{
    public record OrderPaymentFailedIntegrationEvent(int OrderId) : IntegrationEvent;
}

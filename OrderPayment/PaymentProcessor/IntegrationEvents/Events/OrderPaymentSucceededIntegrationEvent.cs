using RainShineStore.EventBus.Events;

namespace RainShineStore.PaymentProcessor.IntegrationEvents.Events
{
    public record OrderPaymentSucceededIntegrationEvent(int OrderId) : IntegrationEvent;
}

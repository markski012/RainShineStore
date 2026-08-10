using Microsoft.Extensions.Options;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Events;
using RainShineStore.PaymentProcessor.IntegrationEvents.Events;
using RainShineStore.PaymentProcessor.Services;

namespace RainShineStore.PaymentProcessor.IntegrationEvents.EventHandling
{
    public class OrderStatusChangedToStockConfirmedIntegrationEventHandler(
    IEventBus eventBus,
    IStripePaymentService stripePaymentService,
    IOptionsMonitor<PaymentOptions> options,
    ILogger<OrderStatusChangedToStockConfirmedIntegrationEventHandler> logger) :
    IIntegrationEventHandler<OrderStatusChangedToStockConfirmedIntegrationEvent>
    {
        public async Task Handle(OrderStatusChangedToStockConfirmedIntegrationEvent @event)
        {
            logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

            IntegrationEvent orderPaymentIntegrationEvent;

            try
            {
                bool paymentSucceeded;

                if (options.CurrentValue.UseStripe)
                {
                    // Real Stripe payment – requires Stripe:SecretKey to be configured
                    paymentSucceeded = await ProcessStripePaymentAsync(@event.OrderId);
                }
                else
                {
                    // Simulation: use the PaymentSucceeded configuration flag
                    paymentSucceeded = options.CurrentValue.PaymentSucceeded;
                    logger.LogInformation("Simulating payment for Order {OrderId}: PaymentSucceeded={PaymentSucceeded}",
                        @event.OrderId, paymentSucceeded);
                }

                orderPaymentIntegrationEvent = paymentSucceeded
                    ? new OrderPaymentSucceededIntegrationEvent(@event.OrderId)
                    : new OrderPaymentFailedIntegrationEvent(@event.OrderId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Payment processing failed for Order {OrderId}. Publishing failure event.", @event.OrderId);
                orderPaymentIntegrationEvent = new OrderPaymentFailedIntegrationEvent(@event.OrderId);
            }

            logger.LogInformation("Publishing integration event: {IntegrationEventId} - ({@IntegrationEvent})",
                orderPaymentIntegrationEvent.Id, orderPaymentIntegrationEvent);

            await eventBus.PublishAsync(orderPaymentIntegrationEvent);
        }

        private async Task<bool> ProcessStripePaymentAsync(int orderId)
        {
            return await stripePaymentService.HasSucceededPaymentForOrderAsync(orderId);
        }
    }
}

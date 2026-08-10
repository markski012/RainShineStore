using MediatR;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Extensions;
using RainShineStore.Ordering.Api.Application.Commands;
using RainShineStore.Ordering.Api.Application.IntegrationEvents.Events;

namespace RainShineStore.Ordering.Api.Application.IntegrationEvents.EventHandling
{
    public class OrderStockConfirmedIntegrationEventHandler(
    IMediator mediator,
    ILogger<OrderStockConfirmedIntegrationEventHandler> logger) :
    IIntegrationEventHandler<OrderStockConfirmedIntegrationEvent>
    {
        public async Task Handle(OrderStockConfirmedIntegrationEvent @event)
        {
            logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

            var command = new SetStockConfirmedOrderStatusCommand(@event.OrderId);

            logger.LogInformation(
                "Sending command: {CommandName} - {IdProperty}: {CommandId} ({@Command})",
                command.GetGenericTypeName(),
                nameof(command.OrderNumber),
                command.OrderNumber,
                command);

            await mediator.Send(command);
        }
    }
}

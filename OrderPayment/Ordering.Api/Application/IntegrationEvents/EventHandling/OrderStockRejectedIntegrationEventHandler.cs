using MediatR;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Extensions;
using RainShineStore.Ordering.Api.Application.Commands;
using RainShineStore.Ordering.Api.Application.IntegrationEvents.Events;

namespace RainShineStore.Ordering.Api.Application.IntegrationEvents.EventHandling
{
    public class OrderStockRejectedIntegrationEventHandler(
    IMediator mediator,
    ILogger<OrderStockRejectedIntegrationEventHandler> logger) : IIntegrationEventHandler<OrderStockRejectedIntegrationEvent>
    {
        public async Task Handle(OrderStockRejectedIntegrationEvent @event)
        {
            logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

            var orderStockRejectedItems = @event.OrderStockItems
                .FindAll(c => !c.HasStock)
                .Select(c => c.ProductId)
                .ToList();

            var command = new SetStockRejectedOrderStatusCommand(@event.OrderId, orderStockRejectedItems);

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

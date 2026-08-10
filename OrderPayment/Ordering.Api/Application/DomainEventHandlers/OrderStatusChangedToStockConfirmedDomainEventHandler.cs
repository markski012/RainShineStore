using MediatR;
using RainShineStore.Ordering.Api.Application.IntegrationEvents;
using RainShineStore.Ordering.Api.Application.IntegrationEvents.Events;
using RainShineStore.Ordering.Api.Extensions;
using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;
using RainShineStore.Ordering.Domain.Events;

namespace RainShineStore.Ordering.Api.Application.DomainEventHandlers
{
    public class OrderStatusChangedToStockConfirmedDomainEventHandler
                : INotificationHandler<OrderStatusChangedToStockConfirmedDomainEvent>
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IBuyerRepository _buyerRepository;
        private readonly ILogger _logger;
        private readonly IOrderingIntegrationEventService _orderingIntegrationEventService;

        public OrderStatusChangedToStockConfirmedDomainEventHandler(
            IOrderRepository orderRepository,
            IBuyerRepository buyerRepository,
            ILogger<OrderStatusChangedToStockConfirmedDomainEventHandler> logger,
            IOrderingIntegrationEventService orderingIntegrationEventService)
        {
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _buyerRepository = buyerRepository ?? throw new ArgumentNullException(nameof(buyerRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _orderingIntegrationEventService = orderingIntegrationEventService;
        }

        public async Task Handle(OrderStatusChangedToStockConfirmedDomainEvent domainEvent, CancellationToken cancellationToken)
        {
            OrderingApiTrace.LogOrderStatusUpdated(_logger, domainEvent.OrderId, OrderStatus.StockConfirmed);

            var order = await _orderRepository.GetAsync(domainEvent.OrderId);
            var buyer = await _buyerRepository.FindByIdAsync(order.BuyerId.Value);

            var integrationEvent = new OrderStatusChangedToStockConfirmedIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid);
            await _orderingIntegrationEventService.AddAndSaveEventAsync(integrationEvent);
        }
    }
}

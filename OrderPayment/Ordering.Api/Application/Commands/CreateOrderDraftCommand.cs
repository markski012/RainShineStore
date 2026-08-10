using MediatR;

namespace RainShineStore.Ordering.Api.Application.Commands
{
    public record CreateOrderDraftCommand(string BuyerId, IEnumerable<BasketItem> Items) : IRequest<OrderDraftDTO>;
}

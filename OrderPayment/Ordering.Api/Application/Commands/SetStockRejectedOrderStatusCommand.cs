using MediatR;

namespace RainShineStore.Ordering.Api.Application.Commands
{
    public record SetStockRejectedOrderStatusCommand(int OrderNumber, List<int> OrderStockItems) : IRequest<bool>;
}

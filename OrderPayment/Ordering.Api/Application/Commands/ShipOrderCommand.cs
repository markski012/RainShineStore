using MediatR;

namespace RainShineStore.Ordering.Api.Application.Commands
{
    public record ShipOrderCommand(int OrderNumber) : IRequest<bool>;
}

using MediatR;

namespace RainShineStore.Ordering.Api.Application.Commands
{
    public record SetAwaitingValidationOrderStatusCommand(int OrderNumber) : IRequest<bool>;
}

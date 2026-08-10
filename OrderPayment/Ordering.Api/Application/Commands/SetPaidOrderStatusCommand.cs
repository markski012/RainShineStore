using MediatR;

namespace RainShineStore.Ordering.Api.Application.Commands
{
    public record SetPaidOrderStatusCommand(int OrderNumber) : IRequest<bool>;
}

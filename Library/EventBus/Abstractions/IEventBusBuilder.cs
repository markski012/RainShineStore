using Microsoft.Extensions.DependencyInjection;

namespace RainShineStore.EventBus.Abstractions;

public interface IEventBusBuilder
{
    public IServiceCollection Services { get; }
}

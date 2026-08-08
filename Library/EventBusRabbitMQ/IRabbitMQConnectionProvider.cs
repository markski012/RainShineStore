using RabbitMQ.Client;

namespace RainShineStore.EventBusRabbitMQ;

public interface IRabbitMQConnectionProvider
{
    IConnection GetConnection();
}


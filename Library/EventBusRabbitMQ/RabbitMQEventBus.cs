using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Events;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace RainShineStore.EventBusRabbitMQ;

public sealed class RabbitMQEventBus(
    ILogger<RabbitMQEventBus> logger,
    IServiceProvider serviceProvider,
    IOptions<EventBusOptions> options,
    IOptions<EventBusSubscriptionInfo> subscriptionOptions,
    IRabbitMQConnectionProvider rabbitMQConnectionProvider) : IEventBus, IHostedService, IDisposable
{
    private const string ExchangeName = "ersmits_event_bus";
    private const string ExchangeType = "topic";

    private readonly string _queueName = options.Value.SubscriptionClientName;
    private readonly EventBusSubscriptionInfo _subscriptionInfo = subscriptionOptions.Value;
    private readonly ActivitySource _activitySource = new("eRSMITS.EventBusRabbitMQ");
    private readonly TextMapPropagator _propagator = Propagators.DefaultTextMapPropagator;

    private IChannel _consumerChannel;

    // -----------------------------------------------------------------------
    // IEventBus: Publish
    // -----------------------------------------------------------------------

    public async Task PublishAsync(IntegrationEvent @event)
    {
        var routingKey = @event.GetType().Name;
        var body = SerializeMessage(@event);
        var activityName = $"{routingKey} publish";

        using var activity = _activitySource.StartActivity(activityName, ActivityKind.Producer);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = @event.Id.ToString(),
            Headers = new Dictionary<string, object>()
        };

        if (activity != null)
        {
            _propagator.Inject(
                new PropagationContext(activity.Context, Baggage.Current),
                properties,
                static (props, key, value) =>
                {
                    props.Headers ??= new Dictionary<string, object>();
                    props.Headers[key] = Encoding.UTF8.GetBytes(value);
                });
        }

        try
        {
            var rabbitMQConnection = rabbitMQConnectionProvider.GetConnection();

            // Use a short-lived channel per publish to avoid concurrency issues
            await using var publishChannel = await rabbitMQConnection.CreateChannelAsync();
            await publishChannel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType,
                durable: true,
                autoDelete: false);

            await publishChannel.BasicPublishAsync(
                exchange: ExchangeName,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: properties,
                body: body);

            logger.LogTrace("Published event {EventId} ({EventName}) to RabbitMQ exchange '{Exchange}'",
                @event.Id, routingKey, ExchangeName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error publishing event {EventId} ({EventName}) to RabbitMQ", @event.Id, routingKey);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }

    // -----------------------------------------------------------------------
    // IHostedService: Start / Stop
    // -----------------------------------------------------------------------

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_queueName))
        {
            logger.LogWarning("RabbitMQ event bus: EventBus:SubscriptionClientName is not configured — consumer will not start");
            return;
        }

        logger.LogInformation("Starting RabbitMQ event bus consumer for queue '{QueueName}'", _queueName);

        try
        {
            var rabbitMQConnection = rabbitMQConnectionProvider.GetConnection();

            _consumerChannel = await rabbitMQConnection.CreateChannelAsync(
                new CreateChannelOptions(publisherConfirmationsEnabled: false, publisherConfirmationTrackingEnabled: false),
                cancellationToken);

            // Declare the exchange (idempotent)
            await _consumerChannel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: ExchangeType,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            // Declare durable queue for this service
            await _consumerChannel.QueueDeclareAsync(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            // Bind queue for each subscribed event type (routing key = event class name)
            foreach (var (eventName, _) in _subscriptionInfo.EventTypes)
            {
                await _consumerChannel.QueueBindAsync(
                    queue: _queueName,
                    exchange: ExchangeName,
                    routingKey: eventName,
                    cancellationToken: cancellationToken);

                logger.LogDebug("Bound queue '{QueueName}' to exchange '{Exchange}' with routing key '{EventName}'",
                    _queueName, ExchangeName, eventName);
            }

            // Limit unacknowledged messages to 10 concurrent
            await _consumerChannel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: cancellationToken);

            var consumer = new AsyncEventingBasicConsumer(_consumerChannel);
            consumer.ReceivedAsync += OnMessageReceived;

            await _consumerChannel.BasicConsumeAsync(
                queue: _queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: cancellationToken);

            logger.LogInformation("RabbitMQ consumer started for queue '{QueueName}' on exchange '{Exchange}'",
                _queueName, ExchangeName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "RabbitMQ consumer for queue '{QueueName}' is unavailable; the service will continue without event-bus subscriptions", _queueName);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Stopping RabbitMQ event bus (queue '{QueueName}')", _queueName);
        return Task.CompletedTask;
    }

    // -----------------------------------------------------------------------
    // IDisposable
    // -----------------------------------------------------------------------

    public void Dispose()
    {
        _consumerChannel?.Dispose();
        _activitySource.Dispose();
    }

    // -----------------------------------------------------------------------
    // Message handling
    // -----------------------------------------------------------------------

    private async Task OnMessageReceived(object sender, BasicDeliverEventArgs args)
    {
        var routingKey = args.RoutingKey;
        var body = Encoding.UTF8.GetString(args.Body.Span);

        // Extract OpenTelemetry trace context from message headers
        var parentContext = _propagator.Extract(default, args.BasicProperties,
            static (props, key) =>
            {
                if (props.Headers?.TryGetValue(key, out var value) == true && value is byte[] bytes)
                    return [Encoding.UTF8.GetString(bytes)];
                return [];
            });
        Baggage.Current = parentContext.Baggage;

        using var activity = _activitySource.StartActivity(
            $"{routingKey} receive", ActivityKind.Consumer, parentContext.ActivityContext);

        try
        {
            await ProcessEvent(routingKey, body);
            await _consumerChannel.BasicAckAsync(args.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error processing RabbitMQ message '{RoutingKey}'", routingKey);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            // Nack without requeue — message goes to dead-letter queue if configured
            await _consumerChannel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private async Task ProcessEvent(string eventName, string message)
    {
        if (logger.IsEnabled(LogLevel.Trace))
            logger.LogTrace("Processing RabbitMQ event: {EventName}", eventName);

        await using var scope = serviceProvider.CreateAsyncScope();

        if (!_subscriptionInfo.EventTypes.TryGetValue(eventName, out var eventType))
        {
            logger.LogWarning("Unable to resolve event type for event name '{EventName}'", eventName);
            return;
        }

        var integrationEvent = DeserializeMessage(message, eventType);

        foreach (var handler in scope.ServiceProvider.GetKeyedServices<IIntegrationEventHandler>(eventType))
        {
            await handler.Handle(integrationEvent);
        }
    }

    // -----------------------------------------------------------------------
    // Serialization helpers
    // -----------------------------------------------------------------------

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "The 'JsonSerializer.IsReflectionEnabledByDefault' feature switch ensures no reflection is used for trimmed apps.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "See above.")]
    private IntegrationEvent DeserializeMessage(string message, Type eventType)
        => (IntegrationEvent)JsonSerializer.Deserialize(message, eventType, _subscriptionInfo.JsonSerializerOptions)!;

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "The 'JsonSerializer.IsReflectionEnabledByDefault' feature switch ensures no reflection is used for trimmed apps.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "See above.")]
    private byte[] SerializeMessage(IntegrationEvent @event)
        => JsonSerializer.SerializeToUtf8Bytes(@event, @event.GetType(), _subscriptionInfo.JsonSerializerOptions);
}

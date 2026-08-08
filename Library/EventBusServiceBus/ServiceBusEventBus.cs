using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using Polly;
using Polly.Retry;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Events;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace RainShineStore.EventBusServiceBus;

public sealed class ServiceBusEventBus(
    ILogger<ServiceBusEventBus> logger,
    IServiceProvider serviceProvider,
    IOptions<EventBusOptions> options,
    IOptions<EventBusSubscriptionInfo> subscriptionOptions,
    ServiceBusTelemetry serviceBusTelemetry,
    ServiceBusClient serviceBusClient,
    ServiceBusAdministrationClient adminClient) : IEventBus, IDisposable, IHostedService
{
    private const string TopicName = "ersmits-event-bus";

    private readonly ResiliencePipeline _pipeline = CreateResiliencePipeline(options.Value.RetryCount);
    private readonly TextMapPropagator _propagator = serviceBusTelemetry.Propagator;
    private readonly ActivitySource _activitySource = serviceBusTelemetry.ActivitySource;
    private readonly string _subscriptionName = options.Value.SubscriptionClientName;
    private readonly EventBusSubscriptionInfo _subscriptionInfo = subscriptionOptions.Value;
    private ServiceBusProcessor _processor;

    public Task PublishAsync(IntegrationEvent @event)
    {
        var routingKey = @event.GetType().Name;

        if (logger.IsEnabled(LogLevel.Trace))
        {
            logger.LogTrace("Publishing event to Azure Service Bus: {EventId} ({EventName})", @event.Id, routingKey);
        }

        var body = SerializeMessage(@event);

        // Start an activity with a name following the semantic convention of the OpenTelemetry messaging specification.
        // https://github.com/open-telemetry/semantic-conventions/blob/main/docs/messaging/messaging-spans.md
        var activityName = $"{routingKey} publish";

        return _pipeline.Execute(async () =>
        {
            using var activity = _activitySource.StartActivity(activityName, ActivityKind.Client);

            // Depending on Sampling (and whether a listener is registered or not), the activity above may not be created.
            // If it is created, then propagate its context. If it is not created, the propagate the Current context, if any.

            ActivityContext contextToInject = default;

            if (activity != null)
            {
                contextToInject = activity.Context;
            }
            else if (Activity.Current != null)
            {
                contextToInject = Activity.Current.Context;
            }

            var message = new ServiceBusMessage(body)
            {
                Subject = routingKey
            };

            static void InjectTraceContextIntoMessage(ServiceBusMessage msg, string key, string value)
            {
                msg.ApplicationProperties[key] = value;
            }

            _propagator.Inject(new PropagationContext(contextToInject, Baggage.Current), message, InjectTraceContextIntoMessage);

            SetActivityContext(activity, routingKey, "publish");

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.LogTrace("Publishing event to Azure Service Bus topic: {EventId}", @event.Id);
            }

            try
            {
                var sender = serviceBusClient.CreateSender(TopicName);
                await using (sender.ConfigureAwait(false))
                {
                    await sender.SendMessageAsync(message);
                }
            }
            catch (Exception ex)
            {
                activity?.SetExceptionTags(ex);
                throw;
            }
        });
    }

    private static void SetActivityContext(Activity activity, string routingKey, string operation)
    {
        if (activity is not null)
        {
            // These tags are added demonstrating the semantic conventions of the OpenTelemetry messaging specification
            // https://github.com/open-telemetry/semantic-conventions/blob/main/docs/messaging/messaging-spans.md
            activity.SetTag("messaging.system", "azureservicebus");
            activity.SetTag("messaging.destination_kind", "topic");
            activity.SetTag("messaging.operation", operation);
            activity.SetTag("messaging.destination.name", routingKey);
            activity.SetTag("messaging.servicebus.subject", routingKey);
        }
    }

    public void Dispose()
    {
        _processor?.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private async Task OnMessageReceived(ProcessMessageEventArgs args)
    {
        static IEnumerable<string> ExtractTraceContextFromMessage(ServiceBusReceivedMessage msg, string key)
        {
            if (msg.ApplicationProperties.TryGetValue(key, out var value))
            {
                return [value?.ToString()];
            }
            return [];
        }

        // Extract the PropagationContext of the upstream parent from the message headers.
        var parentContext = _propagator.Extract(default, args.Message, ExtractTraceContextFromMessage);
        Baggage.Current = parentContext.Baggage;

        // Start an activity with a name following the semantic convention of the OpenTelemetry messaging specification.
        // https://github.com/open-telemetry/semantic-conventions/blob/main/docs/messaging/messaging-spans.md
        var activityName = $"{args.Message.Subject} receive";

        using var activity = _activitySource.StartActivity(activityName, ActivityKind.Client, parentContext.ActivityContext);

        SetActivityContext(activity, args.Message.Subject, "receive");

        var eventName = args.Message.Subject;
        var message = Encoding.UTF8.GetString(args.Message.Body);

        try
        {
            activity?.SetTag("message", message);

            if (message.Contains("throw-fake-exception", StringComparison.InvariantCultureIgnoreCase))
            {
                throw new InvalidOperationException($"Fake exception requested: \"{message}\"");
            }

            await ProcessEvent(eventName, message);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error Processing message \"{Message}\"", message);
            activity?.SetExceptionTags(ex);
        }

        // Complete the message after processing
        await args.CompleteMessageAsync(args.Message);
    }

    private Task OnProcessError(ProcessErrorEventArgs args)
    {
        logger.LogError(args.Exception, "Error processing Service Bus message from {EntityPath}", args.EntityPath);
        return Task.CompletedTask;
    }

    private async Task ProcessEvent(string eventName, string message)
    {
        if (logger.IsEnabled(LogLevel.Trace))
        {
            logger.LogTrace("Processing Azure Service Bus event: {EventName}", eventName);
        }

        await using var scope = serviceProvider.CreateAsyncScope();

        if (!_subscriptionInfo.EventTypes.TryGetValue(eventName, out var eventType))
        {
            logger.LogWarning("Unable to resolve event type for event name {EventName}", eventName);
            return;
        }

        // Deserialize the event
        var integrationEvent = DeserializeMessage(message, eventType);

        // Get all the handlers using the event type as the key
        foreach (var handler in scope.ServiceProvider.GetKeyedServices<IIntegrationEventHandler>(eventType))
        {
            await handler.Handle(integrationEvent);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "The 'JsonSerializer.IsReflectionEnabledByDefault' feature switch, which is set to false by default for trimmed .NET apps, ensures the JsonSerializer doesn't use Reflection.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "See above.")]
    private IntegrationEvent DeserializeMessage(string message, Type eventType)
    {
        return JsonSerializer.Deserialize(message, eventType, _subscriptionInfo.JsonSerializerOptions) as IntegrationEvent;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026:RequiresUnreferencedCode",
        Justification = "The 'JsonSerializer.IsReflectionEnabledByDefault' feature switch, which is set to false by default for trimmed .NET apps, ensures the JsonSerializer doesn't use Reflection.")]
    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "See above.")]
    private byte[] SerializeMessage(IntegrationEvent @event)
    {
        return JsonSerializer.SerializeToUtf8Bytes(@event, @event.GetType(), _subscriptionInfo.JsonSerializerOptions);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting Azure Service Bus connection");

        try
        {
            // Ensure topic and subscription exist (best-effort — may fail with emulator if
            // the management REST port is not accessible; entities are pre-configured via Config.json)
            try
            {
                await EnsureTopicExists();
                await EnsureSubscriptionExists();
            }
            catch (Exception adminEx)
            {
                logger.LogWarning(adminEx,
                    "Service Bus administration API unavailable — skipping topic/subscription setup. " +
                    "Ensure topic '{TopicName}' and subscription '{SubscriptionName}' are pre-configured.",
                    TopicName, _subscriptionName);
            }

            // Create processor for the subscription
            _processor = serviceBusClient.CreateProcessor(TopicName, _subscriptionName, new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 10
            });

            _processor.ProcessMessageAsync += OnMessageReceived;
            _processor.ProcessErrorAsync += OnProcessError;

            await _processor.StartProcessingAsync(cancellationToken);

            logger.LogInformation("Azure Service Bus processor started for topic {TopicName} and subscription {SubscriptionName}", TopicName, _subscriptionName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error starting Azure Service Bus connection");
            throw;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Stopping Azure Service Bus processor");

        if (_processor != null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
        }
    }

    private async Task EnsureTopicExists()
    {
        try
        {
            await adminClient.GetTopicAsync(TopicName);
            logger.LogDebug("Topic {TopicName} already exists", TopicName);
        }
        catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            logger.LogInformation("Creating topic {TopicName}", TopicName);
            try
            {
                await adminClient.CreateTopicAsync(TopicName);
            }
            catch (Exception createEx)
            {
                logger.LogWarning(createEx, "Could not create topic {TopicName} — admin API may be unavailable or entity already exists", TopicName);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not verify topic {TopicName} exists — admin API may be unavailable", TopicName);
        }
    }

    private async Task EnsureSubscriptionExists()
    {
        try
        {
            await adminClient.GetSubscriptionAsync(TopicName, _subscriptionName);
            logger.LogDebug("Subscription {SubscriptionName} already exists", _subscriptionName);

            // Update rules for existing subscription
            await UpdateSubscriptionRules();
        }
        catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            logger.LogInformation("Creating subscription {SubscriptionName} for topic {TopicName}", _subscriptionName, TopicName);

            try
            {
                var subscriptionOptions = new CreateSubscriptionOptions(TopicName, _subscriptionName);
                await adminClient.CreateSubscriptionAsync(subscriptionOptions);

                try
                {
                    await adminClient.DeleteRuleAsync(TopicName, _subscriptionName, "$Default");
                }
                catch
                {
                    // Ignore if default rule doesn't exist
                }

                await CreateSubscriptionRules();
            }
            catch (Exception createEx)
            {
                logger.LogWarning(createEx, "Could not create subscription {SubscriptionName} — admin API may be unavailable or entity already exists", _subscriptionName);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not verify subscription {SubscriptionName} exists — admin API may be unavailable", _subscriptionName);
        }
    }

    private async Task CreateSubscriptionRules()
    {
        foreach (var (eventName, _) in _subscriptionInfo.EventTypes)
        {
            try
            {
                var ruleOptions = new CreateRuleOptions
                {
                    Name = eventName,
                    Filter = new CorrelationRuleFilter
                    {
                        Subject = eventName
                    }
                };

                await adminClient.CreateRuleAsync(TopicName, _subscriptionName, ruleOptions);
                logger.LogDebug("Created rule for event {EventName}", eventName);
            }
            catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityAlreadyExists)
            {
                logger.LogDebug("Rule for event {EventName} already exists", eventName);
            }
        }
    }

    private async Task UpdateSubscriptionRules()
    {
        // Get existing rules
        var existingRules = new HashSet<string>();
        await foreach (var rule in adminClient.GetRulesAsync(TopicName, _subscriptionName))
        {
            existingRules.Add(rule.Name);
        }

        // Add missing rules
        foreach (var (eventName, _) in _subscriptionInfo.EventTypes)
        {
            if (!existingRules.Contains(eventName))
            {
                try
                {
                    var ruleOptions = new CreateRuleOptions
                    {
                        Name = eventName,
                        Filter = new CorrelationRuleFilter
                        {
                            Subject = eventName
                        }
                    };

                    await adminClient.CreateRuleAsync(TopicName, _subscriptionName, ruleOptions);
                    logger.LogInformation("Added rule for event {EventName}", eventName);
                }
                catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityAlreadyExists)
                {
                    logger.LogDebug("Rule for event {EventName} already exists", eventName);
                }
            }
        }
    }

    private static ResiliencePipeline CreateResiliencePipeline(int retryCount)
    {
        // See https://www.pollydocs.org/strategies/retry.html
        var retryOptions = new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder().Handle<ServiceBusException>(),
            MaxRetryAttempts = retryCount,
            DelayGenerator = (context) => ValueTask.FromResult(GenerateDelay(context.AttemptNumber))
        };

        return new ResiliencePipelineBuilder()
            .AddRetry(retryOptions)
            .Build();

        static TimeSpan? GenerateDelay(int attempt)
        {
            return TimeSpan.FromSeconds(Math.Pow(2, attempt));
        }
    }
}
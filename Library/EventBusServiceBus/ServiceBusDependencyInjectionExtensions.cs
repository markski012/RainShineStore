using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RainShineStore.EventBus.Abstractions;

namespace RainShineStore.EventBusServiceBus;

public static class ServiceBusDependencyInjectionExtensions
{
    // {
    //   "AzureServiceBus": {
    //     "FullyQualifiedNamespace": "your-namespace.servicebus.windows.net"
    //   },
    //   "EventBus": {
    //     "SubscriptionClientName": "...",
    //     "RetryCount": 10
    //   }
    // }

    private const string ServiceBusSectionName = "AzureServiceBus";
    private const string EventBusSectionName = "EventBus";

    public static IEventBusBuilder AddServiceBusEventBus(this IHostApplicationBuilder builder, string connectionName)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Aspire injects the connection string via ConnectionStrings:connectionName — check this FIRST
        // so that emulator/local connection strings always win over appsettings placeholders.
        var connectionStringOrNamespace = builder.Configuration.GetConnectionString(connectionName)
            ?? builder.Configuration[$"{ServiceBusSectionName}:FullyQualifiedNamespace"];

        if (string.IsNullOrWhiteSpace(connectionStringOrNamespace))
        {
            throw new InvalidOperationException(
                $"Azure Service Bus namespace not configured. Please provide either '{ServiceBusSectionName}:FullyQualifiedNamespace' or ConnectionStrings:{connectionName} in configuration.");
        }

        if (connectionStringOrNamespace.Contains("Endpoint=", StringComparison.OrdinalIgnoreCase))
        {
            // Full connection string provided (e.g. emulator or SAS key) — use it directly
            var connectionString = connectionStringOrNamespace;
            builder.Services.AddSingleton(sp => new ServiceBusClient(connectionString));
            builder.Services.AddSingleton(sp => new ServiceBusAdministrationClient(connectionString));
        }
        else
        {
            // Only a fully-qualified namespace provided — use DefaultAzureCredential (managed identity / Azure AD)
            var fullyQualifiedNamespace = connectionStringOrNamespace;
            var credential = new DefaultAzureCredential();
            builder.Services.AddSingleton(sp => new ServiceBusClient(fullyQualifiedNamespace, credential));
            builder.Services.AddSingleton(sp => new ServiceBusAdministrationClient(fullyQualifiedNamespace, credential));
        }

        // Add OpenTelemetry support
        builder.Services.AddOpenTelemetry()
           .WithTracing(tracing =>
           {
               tracing.AddSource(ServiceBusTelemetry.ActivitySourceName);
           });

        // Options support
        builder.Services.Configure<EventBusOptions>(builder.Configuration.GetSection(EventBusSectionName));

        // Abstractions on top of the core client API
        builder.Services.AddSingleton<ServiceBusTelemetry>();
        builder.Services.AddSingleton<IEventBus, ServiceBusEventBus>();

        // Start consuming messages as soon as the application starts
        builder.Services.AddSingleton<IHostedService>(sp => (ServiceBusEventBus)sp.GetRequiredService<IEventBus>());

        return new EventBusBuilder(builder.Services);
    }

    private class EventBusBuilder(IServiceCollection services) : IEventBusBuilder
    {
        public IServiceCollection Services => services;
    }
}

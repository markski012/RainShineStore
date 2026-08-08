using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RainShineStore.EventBus.Abstractions;

namespace RainShineStore.EventBusRabbitMQ;

public static class RabbitMQEventBusDependencyInjectionExtensions
{
    // Expected configuration shape:
    // {
    //   "EventBus": {
    //     "SubscriptionClientName": "basket-api",
    //     "RetryCount": 10
    //   }
    // }

    private const string EventBusSectionName = "EventBus";

    public static IEventBusBuilder AddRabbitMQEventBus(this IHostApplicationBuilder builder, string connectionName)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var resolvedConnectionString = ResolveRabbitMqConnectionString(builder.Configuration, connectionName);
        if (!string.IsNullOrWhiteSpace(resolvedConnectionString))
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{connectionName}"] = resolvedConnectionString,
            });
        }

        // Registers RabbitMQ.Client.IConnection as a singleton via Aspire component
        builder.AddRabbitMQClient(connectionName);

        // Configure EventBus options from the "EventBus" config section
        builder.Services.Configure<EventBusOptions>(builder.Configuration.GetSection(EventBusSectionName));

        builder.Services.AddSingleton<IRabbitMQConnectionProvider, ServiceProviderRabbitMQConnectionProvider>();

        // Register the event bus as both a singleton service and a hosted service
        builder.Services.AddSingleton<IEventBus, RabbitMQEventBus>();
        builder.Services.AddSingleton<IHostedService>(sp => (RabbitMQEventBus)sp.GetRequiredService<IEventBus>());

        return new RabbitMQEventBusBuilder(builder.Services);
    }

    private static string? ResolveRabbitMqConnectionString(IConfiguration configuration, string connectionName)
    {
        var connectionString = configuration.GetConnectionString(connectionName);
        if (string.IsNullOrWhiteSpace(connectionString) ||
            !Uri.TryCreate(connectionString, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, "amqp", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(uri.UserInfo))
        {
            return connectionString;
        }

        var userName = Environment.GetEnvironmentVariable("RABBITMQ_USER");
        var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD");

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            var envValues = TryReadDotEnvRabbitMqCredentials();

            if (string.IsNullOrWhiteSpace(userName))
            {
                userName = envValues.UserName;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                password = envValues.Password;
            }
        }

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            if (!string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase))
            {
                return connectionString;
            }

            userName = "guest";
            password = "guest";
        }

        var uriBuilder = new UriBuilder(uri)
        {
            UserName = userName,
            Password = password,
        };

        return uriBuilder.Uri.ToString();
    }

    private static (string? UserName, string? Password) TryReadDotEnvRabbitMqCredentials()
    {
        var directory = Directory.GetCurrentDirectory();

        while (!string.IsNullOrWhiteSpace(directory))
        {
            var envFilePath = Path.Combine(directory, ".env");
            if (File.Exists(envFilePath))
            {
                string? userName = null;
                string? password = null;

                foreach (var rawLine in File.ReadLines(envFilePath))
                {
                    var line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith('#'))
                    {
                        continue;
                    }

                    var separatorIndex = line.IndexOf('=');
                    if (separatorIndex <= 0)
                    {
                        continue;
                    }

                    var key = line[..separatorIndex].Trim();
                    var value = line[(separatorIndex + 1)..].Trim().Trim('"');

                    if (string.Equals(key, "RABBITMQ_USER", StringComparison.Ordinal))
                    {
                        userName = value;
                    }
                    else if (string.Equals(key, "RABBITMQ_PASSWORD", StringComparison.Ordinal))
                    {
                        password = value;
                    }
                }

                return (userName, password);
            }

            directory = Directory.GetParent(directory)?.FullName ?? string.Empty;
        }

        return (null, null);
    }

    private sealed class RabbitMQEventBusBuilder(IServiceCollection services) : IEventBusBuilder
    {
        public IServiceCollection Services { get; } = services;
    }

    private sealed class ServiceProviderRabbitMQConnectionProvider(IServiceProvider serviceProvider) : IRabbitMQConnectionProvider
    {
        public RabbitMQ.Client.IConnection GetConnection() => serviceProvider.GetRequiredService<RabbitMQ.Client.IConnection>();
    }
}

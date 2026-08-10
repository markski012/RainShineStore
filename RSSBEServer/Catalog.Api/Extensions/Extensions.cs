using Amazon.Runtime;
using Amazon.S3;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OpenAI;
using RainShineStore.Catalog.Api.Infrastructure;
using RainShineStore.Catalog.Api.IntegrationEvents;
using RainShineStore.Catalog.Api.IntegrationEvents.EventHandling;
using RainShineStore.Catalog.Api.Services;
using RainShineStore.IntegrationEventLogEF.Services;
using RainShineStore.EventBusRabbitMQ;
using RainShineStore.EventBus.Extensions;
using RainShineStore.Catalog.Api.IntegrationEvents.Events;

namespace RainShineStore.Catalog.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.AddSqlServerDbContext<CatalogContext>("catalogdb", configureDbContextOptions: dbContextOptionsBuilder =>
        {
            dbContextOptionsBuilder.ConfigureWarnings(w =>
                w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        builder.Services.AddMigration<CatalogContext, CatalogContextSeed>();
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<CatalogContext>("database", tags: ["ready"]);

        builder.Services.AddTransient<IIntegrationEventLogService, IntegrationEventLogService<CatalogContext>>();
        builder.Services.AddTransient<ICatalogIntegrationEventService, CatalogIntegrationEventService>();

        builder.AddRabbitMQEventBus("eventbus")
               .AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>()
               .AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();

        builder.Services.AddOptions<CatalogOptions>()
            .BindConfiguration(nameof(CatalogOptions));

        // S3-compatible storage or plain HTTP fallback for local development.      
        builder.Services.AddOptions<CloudStorageOptions>()
            .BindConfiguration("CloudStorage");

        var cloudOpts = builder.Configuration.GetSection("CloudStorage").Get<CloudStorageOptions>();

        if (cloudOpts?.IsS3Configured == true)
        {
            // S3-authenticated path: AWS Signature V4 for MinIO
            builder.Services.AddSingleton<IAmazonS3>(sp =>
            {
                var opts = sp.GetRequiredService<IOptions<CloudStorageOptions>>().Value;
                var creds = new BasicAWSCredentials(opts.AccessKey, opts.SecretKey);
                var cfg = new AmazonS3Config
                {
                    ServiceURL = opts.BaseUrl,
                    ForcePathStyle = opts.ForcePathStyle,
                    AuthenticationRegion = opts.Region,   // MinIO ignores region but SDK requires one for SigV4
                };
                return new AmazonS3Client(creds, cfg);
            });

            builder.Services.AddTransient<ICatalogPictureService, S3PictureService>();
            builder.Services.AddHostedService<S3BucketInitializer>();
        }
        else
        {
            // Fallback: plain HTTP (local dev without credentials)
#pragma warning disable EXTEXP0001
            builder.Services.AddHttpClient<ICatalogPictureService, HttpStoragePictureService>()
                .RemoveAllResilienceHandlers()
                .AddStandardResilienceHandler(o =>
                {
                    o.AttemptTimeout.Timeout = TimeSpan.FromMinutes(2);
                    o.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(6);
                    o.Retry.MaxRetryAttempts = 1;
                    o.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(5);
                });

            builder.Services.AddHttpClient("bucket-init")
                .RemoveAllResilienceHandlers()
                .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(30));
#pragma warning restore EXTEXP0001

            builder.Services.AddHostedService<HttpBucketInitializer>();
        }

        if (builder.Configuration["AI:Ollama:Endpoint"] is string ollamaEndpoint && !string.IsNullOrWhiteSpace(ollamaEndpoint))
        {
            builder.Services.AddEmbeddingGenerator<string, Embedding<float>>(services =>
                new OllamaApiClient(
                    new Uri(ollamaEndpoint),
                    services.GetRequiredService<IConfiguration>()["AI:Ollama:EmbeddingModel"] ?? string.Empty));
        }
        else if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("openai")))
        {
            builder.AddOpenAIClientFromConfiguration("openai");
            builder.Services.AddEmbeddingGenerator<string, Embedding<float>>(services =>
            {
                var openAIClient = services.GetRequiredService<OpenAIClient>();
                var modelName = builder.Configuration["AI:OpenAI:EmbeddingModel"]!;
                return openAIClient.GetEmbeddingClient(modelName).AsIEmbeddingGenerator();
            });
        }

        builder.Services.AddScoped<ICatalogAI, CatalogAI>();
    }
}

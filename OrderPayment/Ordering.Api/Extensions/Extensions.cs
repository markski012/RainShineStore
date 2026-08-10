using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RainShineStore.EventBus.Abstractions;
using RainShineStore.EventBus.Extensions;
using RainShineStore.IntegrationEventLogEF.Services;
using RainShineStore.Ordering.Api.Application.Behaviors;
using RainShineStore.Ordering.Api.Application.Commands;
using RainShineStore.Ordering.Api.Application.IntegrationEvents;
using RainShineStore.Ordering.Api.Application.IntegrationEvents.EventHandling;
using RainShineStore.Ordering.Api.Application.IntegrationEvents.Events;
using RainShineStore.Ordering.Api.Infrastructure;
using RainShineStore.Ordering.Api.Infrastructure.Services;
using RainShineStore.Ordering.Infrastructure;
using RainShineStore.ServiceDefaults;
using RainShineStore.EventBusRabbitMQ;
using RainShineStore.Ordering.Api.Application.Validations;
using RainShineStore.Ordering.Api.Application.Queries;
using RainShineStore.Ordering.Infrastructure.Repositories;
using RainShineStore.Ordering.Domain.AggregatesModel.OrderAggregate;
using RainShineStore.Ordering.Infrastructure.Idempotency;
using RainShineStore.Ordering.Domain.AggregatesModel.BuyerAggregate;

namespace RainShineStore.Ordering.Api.Extensions
{
    internal static class Extensions
    {
        public static void AddApplicationServices(this IHostApplicationBuilder builder)
        {
            var services = builder.Services;

            // Add the authentication services to DI
            builder.AddDefaultAuthentication();

            // Pooling is disabled because of the following error:
            // Unhandled exception. System.InvalidOperationException:
            // The DbContext of type 'OrderingContext' cannot be pooled because it does not have a public constructor accepting a single parameter of type DbContextOptions or has more than one constructor.
            services.AddDbContext<OrderingContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("orderingdb"));
            });
            builder.EnrichSqlServerDbContext<OrderingContext>();

            services.AddMigration<OrderingContext, OrderingContextSeed>();

            // Add the integration services that consume the DbContext
            services.AddTransient<IIntegrationEventLogService, IntegrationEventLogService<OrderingContext>>();

            services.AddTransient<IOrderingIntegrationEventService, OrderingIntegrationEventService>();

            builder.AddRabbitMQEventBus("eventbus")
                   .AddEventBusSubscriptions();

            services.AddHttpContextAccessor();
            services.AddTransient<IIdentityService, IdentityService>();

            // Configure mediatR
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssemblyContaining(typeof(Program));

                cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
                cfg.AddOpenBehavior(typeof(ValidatorBehavior<,>));
                cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
            });

            // Register the command validators for the validator behavior (validators based on FluentValidation library)
            services.AddSingleton<IValidator<CancelOrderCommand>, CancelOrderCommandValidator>();
            services.AddSingleton<IValidator<CreateOrderCommand>, CreateOrderCommandValidator>();
            services.AddSingleton<IValidator<IdentifiedCommand<CreateOrderCommand, int>>, IdentifiedCommandValidator>();
            services.AddSingleton<IValidator<ShipOrderCommand>, ShipOrderCommandValidator>();

            services.AddScoped<IOrderQueries, OrderQueries>();
            services.AddSingleton<IStripePaymentService, StripePaymentService>();
            services.AddScoped<IBuyerRepository, BuyerRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IRequestManager, RequestManager>();

            // reCAPTCHA v3 server-side verification
            services.AddHttpClient("recaptcha", c =>
            {
                c.Timeout = TimeSpan.FromSeconds(10);
                c.BaseAddress = new Uri("https://www.google.com");
            });
            services.AddScoped<RainShineStore.Ordering.Api.Infrastructure.Services.RecaptchaService>();
        }

        private static void AddEventBusSubscriptions(this IEventBusBuilder eventBus)
        {
            eventBus.AddSubscription<GracePeriodConfirmedIntegrationEvent, GracePeriodConfirmedIntegrationEventHandler>();
            eventBus.AddSubscription<OrderStockConfirmedIntegrationEvent, OrderStockConfirmedIntegrationEventHandler>();
            eventBus.AddSubscription<OrderStockRejectedIntegrationEvent, OrderStockRejectedIntegrationEventHandler>();
            eventBus.AddSubscription<OrderPaymentFailedIntegrationEvent, OrderPaymentFailedIntegrationEventHandler>();
            eventBus.AddSubscription<OrderPaymentSucceededIntegrationEvent, OrderPaymentSucceededIntegrationEventHandler>();
        }
    }
}

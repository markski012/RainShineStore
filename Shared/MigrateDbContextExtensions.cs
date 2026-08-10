using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Microsoft.AspNetCore.Hosting;

internal static class MigrateDbContextExtensions
{
    private static readonly string ActivitySourceName = "DbMigrations";
    private static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    private const int MaxMigrationAttempts = 10;
    private static readonly TimeSpan MigrationRetryDelay = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddMigration<TContext>(this IServiceCollection services)
        where TContext : DbContext
        => services.AddMigration<TContext>((_, _) => Task.CompletedTask);

    public static IServiceCollection AddMigration<TContext>(this IServiceCollection services, Func<TContext, IServiceProvider, Task> seeder)
        where TContext : DbContext
    {
        // Enable migration tracing
        services.AddOpenTelemetry().WithTracing(tracing => tracing.AddSource(ActivitySourceName));

        return services.AddHostedService(sp => new MigrationHostedService<TContext>(sp, seeder));
    }

    public static IServiceCollection AddMigration<TContext, TDbSeeder>(this IServiceCollection services)
        where TContext : DbContext
        where TDbSeeder : class, IDbSeeder<TContext>
    {
        services.AddScoped<IDbSeeder<TContext>, TDbSeeder>();
        return services.AddMigration<TContext>((context, sp) => sp.GetRequiredService<IDbSeeder<TContext>>().SeedAsync(context));
    }

    private static async Task MigrateDbContextAsync<TContext>(this IServiceProvider services, Func<TContext, IServiceProvider, Task> seeder, CancellationToken cancellationToken = default) where TContext : DbContext
    {
        for (var attempt = 1; attempt <= MaxMigrationAttempts; attempt++)
        {
            using var scope = services.CreateScope();
            var scopeServices = scope.ServiceProvider;
            var logger = scopeServices.GetRequiredService<ILogger<TContext>>();
            var context = scopeServices.GetRequiredService<TContext>();

            using var activity = ActivitySource.StartActivity($"Migration operation {typeof(TContext).Name}");

            try  
            {
                logger.LogInformation("Migrating database associated with context {DbContextName}", typeof(TContext).Name);

                var strategy = context.Database.CreateExecutionStrategy();

                await strategy.ExecuteAsync(ct => InvokeSeeder(seeder, context, scopeServices, ct), cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < MaxMigrationAttempts)
            {
                logger.LogWarning(
                    ex,
                    "Migration attempt {Attempt}/{MaxAttempts} failed for context {DbContextName}. Retrying in {DelaySeconds}s.",
                    attempt,
                    MaxMigrationAttempts,
                    typeof(TContext).Name,
                    MigrationRetryDelay.TotalSeconds);

                activity?.SetExceptionTags(ex);
                await Task.Delay(MigrationRetryDelay, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while migrating the database used on context {DbContextName}", typeof(TContext).Name);

                activity?.SetExceptionTags(ex);

                throw;
            }
        }
    }

    private static async Task InvokeSeeder<TContext>(Func<TContext, IServiceProvider, Task> seeder, TContext context, IServiceProvider services, CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        using var activity = ActivitySource.StartActivity($"Migrating {typeof(TContext).Name}");

        try
        {
            await context.Database.MigrateAsync(cancellationToken);
            await seeder(context, services);
        }
        catch (Exception ex)
        {
            activity?.SetExceptionTags(ex);

            throw;
        }
    }

    private class MigrationHostedService<TContext>(IServiceProvider serviceProvider, Func<TContext, IServiceProvider, Task> seeder)
        : BackgroundService where TContext : DbContext
    {
        public override Task StartAsync(CancellationToken cancellationToken)
        {
            return serviceProvider.MigrateDbContextAsync(seeder, cancellationToken);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return Task.CompletedTask;
        }
    }
}
public interface IDbSeeder<in TContext> where TContext : DbContext
{
    Task SeedAsync(TContext context);
}

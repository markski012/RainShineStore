using RainShineStore.IdentityService.Api.Extensions;
using RainShineStore.IdentityService.Api.HealthChecks;
using RainShineStore.IdentityService.Api.Middleware;
using RainShineStore.IdentityService.Api.Workers;
using RainShineStore.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddApplicationServices();

builder.Services.AddControllers();

var withApiVersioning = builder.Services.AddApiVersioning().AddMvc();
builder.AddDefaultOpenApi(withApiVersioning);

var app = builder.Build();

// ── Seed OpenIddict scopes/clients/roles synchronously at startup so that
// redirect URIs (which depend on Aspire-allocated ports) are always current
// before Kestrel accepts the first request. OpenIddictSeedWorker acts as a
// background fallback if this fails.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RainShineStore.IdentityService.Api.Data.ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();

    var seedingHealthCheck = scope.ServiceProvider.GetRequiredService<SeedingHealthCheck>();
    try
    {
        await using var asyncScope = app.Services.CreateAsyncScope();
        await OpenIddictSeedWorker.SeedAllAsync(asyncScope, app.Configuration, default);
        seedingHealthCheck.MarkSeeded();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Startup OpenIddict seeding failed; the background worker will retry.");
        seedingHealthCheck.MarkFailed();
    }
}

// A client (e.g. an orchestrator's health-check probe, or a browser navigating
// away) can abort a request while it's still in flight — most commonly while a
// health check is waiting on SQL Server. ASP.NET Core deliberately rethrows that
// as TaskCanceledException/OperationCanceledException rather than treating it as
// Unhealthy, which otherwise shows up as a scary unhandled-exception 500 in
// Development. There's nothing to do for an aborted request, so swallow it here.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
    }
});

app.MapDefaultEndpoints();

app.UseStatusCodePages();

// Validates that OIDC clients hitting /connect/* belong to this server's realm.
app.UseMiddleware<RealmMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

app.UseDefaultOpenApi();
app.Run();

public partial class Program { }

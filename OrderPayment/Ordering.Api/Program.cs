using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using RainShineStore.Ordering.Api.Apis;
using RainShineStore.Ordering.Api.Extensions;
using RainShineStore.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddApplicationServices();

builder.Services.AddProblemDetails();

var withApiVersioning = builder.Services.AddApiVersioning();
builder.AddDefaultOpenApi(withApiVersioning);

var app = builder.Build();

app.MapDefaultEndpoints();

app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();

app.NewVersionedApi("Ordering")
   .MapOrdersApiV1();

app.NewVersionedApi("Payment")
   .MapPaymentApiV1();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }))
   .AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

app.UseDefaultOpenApi();
app.Run();

public partial class Program { }

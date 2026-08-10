using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using RainShineStore.Catalog.Api.Apis;
using RainShineStore.Catalog.Api.Extensions;
using RainShineStore.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddApplicationServices();
builder.AddDefaultAuthentication();
builder.Services.AddProblemDetails();
// Add services to the container.

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevelopmentPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:20730",  // RainShineWebApp HTTP
                "https://localhost:30710"  // RainShineWebApp HTTPS
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var withApiVersioning = builder.Services.AddApiVersioning();
builder.AddDefaultOpenApi(withApiVersioning);


var app = builder.Build();

app.UseStatusCodePages();

app.UseCors("DevelopmentPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.NewVersionedApi("Catalog")
   .MapCatalogApiV1();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }))
   .AllowAnonymous();

app.MapHealthChecks("/alive", new HealthCheckOptions
{
Predicate = check => check.Tags.Contains("live")
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

app.UseDefaultOpenApi();
app.Run();

public partial class Program { }

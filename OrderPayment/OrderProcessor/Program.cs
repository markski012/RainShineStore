using RainShineStore.OrderProcessor.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();
builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.MapDefaultEndpoints();

await app.RunAsync();
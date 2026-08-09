using RainShineStore.Basket.Api.Extensions;
using RainShineStore.Basket.Api.Grpc;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();
builder.AddServiceDefaults();

builder.AddApplicationServices();

builder.Services.AddGrpc();

var app = builder.Build();

app.MapDefaultEndpoints();

app.UseAuthentication();
app.UseAuthorization();

app.MapGrpcService<BasketServices>();

app.Run();

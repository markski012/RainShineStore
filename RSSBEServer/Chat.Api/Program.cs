using RainShineStore.Chat.Api.Extensions;
using RainShineStore.Chat.Api.Hubs;
using RainShineStore.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddApplicationServices();

// Add services to the container.

builder.Services.AddControllers();

var withApiVersioning = builder.Services.AddApiVersioning().AddMvc();
builder.AddDefaultOpenApi(withApiVersioning);

var app = builder.Build();

app.MapDefaultEndpoints();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

app.UseDefaultOpenApi();
app.Run();

public partial class Program { }

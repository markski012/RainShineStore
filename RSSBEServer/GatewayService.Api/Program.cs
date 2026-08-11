using RainShineStore.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();

var withApiVersioning = builder.Services.AddApiVersioning().AddMvc();
builder.AddDefaultOpenApi(withApiVersioning);

// YARP reverse proxy — routes/clusters are defined in the "ReverseProxy" config
// section (see appsettings.json). AddServiceDiscoveryDestinationResolver() lets
// cluster destinations use Aspire service-discovery addresses
// (e.g. "http://catalog-api") instead of hardcoded hosts/ports.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.MapDefaultEndpoints();

app.UseAuthorization();

app.MapControllers();
app.MapReverseProxy();

app.UseDefaultOpenApi();
app.Run();

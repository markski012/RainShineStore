using RainShineStore.Web;
using RainShineStore.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Required by app.UseOutputCache() below.
builder.Services.AddOutputCache();

// Chat.Api client — powers the client-to-client / client-to-support live chat
// feature (WebRTC signaling + TURN credential minting + message history).
// Uses Aspire service discovery ("https+http://chat-api") so no hardcoded
// base address is needed in dev; falls back to ChatApi:BaseUrl in production
// (see appsettings.Production.json).
builder.Services.AddHttpClient("ChatApi", client =>
{
    var baseUrl = builder.Configuration["ChatApi:BaseUrl"] ?? "https+http://chat-api";
    client.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();

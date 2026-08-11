using RainShineStore.AppHost;

var builder = DistributedApplication.CreateBuilder(args);
builder.AddForwardedHeaders();

// RabbitMQ: connects directly to a natively-installed RabbitMQ instance
// instead of provisioning a Docker container, matching the SQL Server
// connection-string pattern below. The connection string is resolved from
// configuration (see ConnectionStrings:eventbus in appsettings.Development.json).
var rabbitMq = builder.AddConnectionString("eventbus");

var redis = builder.AddRedis("redis");

// SQL Server: connects directly to the local RSMITSQL named instance instead of
// provisioning a Docker SQL Server container. Connection strings are resolved
// from configuration (see ConnectionStrings in appsettings.Development.json).
// Resource name "admindb" maps to the real "RsstorEntities" database used in production.
var catalogDb = builder.AddConnectionString("catalogdb");
var orderDb = builder.AddConnectionString("orderingdb");
var webhooksDb = builder.AddConnectionString("webhooksdb");
var chatDb = builder.AddConnectionString("chatdb");
var adminDb = builder.AddConnectionString("admindb");
var deliveryDb = builder.AddConnectionString("deliverydb");
var identityDb = builder.AddConnectionString("identitydb");

var storageBaseUrl = builder.Configuration["CloudStorage:BaseUrl"];
var storageBucketName = builder.Configuration["CloudStorage:BucketName"] ?? "rainshine-products";

var launchProfileName = ShouldUseHttpForEndpoints() ? "http" : "https";

// ── IdentityService — runs locally in dev via Aspire ─────────────────────────
// In production the deployed https://auth.rsmits.it is used instead.
// Fixed port (37528) so the mobile app (RainShineStoreMobile) and other
// external dev clients can target a stable Identity URL across AppHost
// restarts, instead of Aspire's normally-randomized dynamic port allocation.
// See RainShineStoreMobile/Configuration/AppSettings.cs (IdentityBaseUrl).
var identityApi = builder.AddProject<Projects.IdentityService_Api>("identity-api")
    .WithReference(identityDb)
    .WithEndpoint(port: 37528, scheme: launchProfileName, name: launchProfileName, isProxied: false)
    .WithHttpHealthCheck("/health/ready");

var identityEndpoint = identityApi.GetEndpoint(launchProfileName);

var apiService = builder.AddProject<Projects.RainShineStore_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

var basketApi = builder.AddProject<Projects.Basket_Api>("basket-api")
    .WithReference(rabbitMq)
    .WithReference(redis)
    .WithEndpoint(port: 20308, scheme: launchProfileName, name: launchProfileName, isProxied: false)
    .WithEnvironment("Identity__Url", identityEndpoint);

var catalogApi = builder.AddProject<Projects.Catalog_Api>("catalog-api")
    .WithReference(rabbitMq)
    .WithReference(catalogDb)
    .WithHttpHealthCheck("/health/ready")
    .WithEnvironment("CloudStorage__BaseUrl", storageBaseUrl)
    .WithEnvironment("CloudStorage__BucketName", storageBucketName)
    .WithEnvironment("Identity__Url", identityEndpoint);

var searchServiceApi = builder.AddProject<Projects.SearchService_Api>("searchservice-api")
    .WithReference(rabbitMq)
    .WithReference(catalogApi)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Url", identityEndpoint);

var orderingApi = builder.AddProject<Projects.Ordering_Api>("ordering-api")
    .WithReference(rabbitMq)
    .WithReference(orderDb)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Url", identityEndpoint);

var adminApi = builder.AddProject<Projects.Admin_Api>("admin-api")
    .WithReference(rabbitMq)
    .WithReference(adminDb)
    .WithEnvironment("Identity__Url", identityEndpoint);

// ── Chat — WebRTC signaling + text-chat history for client-to-client and
// client-to-support live chat. Uses the standalone Coturn TURN/STUN server
// (see infra/coturn/) for NAT traversal between peers' browsers.
var chatApi = builder.AddProject<Projects.Chat_Api>("chat-api")
    .WithReference(chatDb)
    .WaitFor(identityApi)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Url", identityEndpoint)
    .WithEnvironment("Coturn__Realm", builder.Configuration["Coturn:Realm"])
    .WithEnvironment("Coturn__StaticAuthSecret", builder.Configuration["Coturn:StaticAuthSecret"])
    .WithEnvironment("Coturn__Urls__0", builder.Configuration["Coturn:Urls:0"])
    .WithEnvironment("Coturn__Urls__1", builder.Configuration["Coturn:Urls:1"]);

var adminWeb = builder.AddProject<Projects.Admin_Web>("admin-web")
    .WithReference(adminApi)
    .WithReference(chatApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

var deliveryApi = builder.AddProject<Projects.Delivery_Api>("delivery-api")
    .WithReference(rabbitMq)
    .WithReference(deliveryDb)
    .WithEnvironment("Identity__Url", identityEndpoint);

var driverWeb = builder.AddProject<Projects.Driver_Web>("driver-web")
    .WithReference(deliveryApi)
    .WithReference(adminApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

// Fixed port (32738) so the mobile app can target a stable Gateway URL across
// AppHost restarts. See RainShineStoreMobile/Configuration/AppSettings.cs
// (GatewayBaseUrl).
var gatewayService = builder.AddProject<Projects.GatewayService_Api>("gatewayservice-api")
    .WithReference(catalogApi)
    .WithReference(orderingApi)
    .WithReference(searchServiceApi)
    .WithEndpoint(port: 32738, scheme: launchProfileName, name: launchProfileName, isProxied: false)
    .WithExternalHttpEndpoints();

// ── Storefront ────────────────────────────────────────────────────────────────
var rainshineWeb = builder.AddProject<Projects.RainShineStore_Web>("webfrontend")
    .WithReference(catalogApi)
    .WithReference(basketApi)
    .WithReference(orderingApi)
    .WithReference(searchServiceApi).WaitFor(searchServiceApi)
    .WithReference(chatApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

// ── Webhooks ──────────────────────────────────────────────────────────────────
var webhooksApi = builder.AddProject<Projects.Webhooks_Api>("webhooks-api")
    .WithReference(rabbitMq)
    .WithReference(webhooksDb)
    .WithEnvironment("IdentityUrl", identityEndpoint)
    .WithEnvironment("WebhookSecurity__AllowPrivateWebhookUrls", "true")
    .WithEnvironment("WebhookSecurity__RequireHttpsCallbackUrls", "false")
    .WithExternalHttpEndpoints();

var webhooksClient = builder.AddProject<Projects.Webhooks_Web>("webhooks-web")
    .WithReference(webhooksApi)
    .WithEnvironment("IdentityUrl", identityEndpoint)
    .WithEnvironment("WebhookClientOptions__ValidateToken", "true")
    .WithExternalHttpEndpoints();

// CallBackUrl = the webhooksclient's own base URL (used as OIDC SignedOutRedirectUri).
// Webhooks.Web only defines an "http" launch profile (no "https"), so use "http"
// explicitly rather than launchProfileName - requesting a nonexistent "https"
// endpoint here would make DCP fail to resolve this env var and send
// webhooks-web straight to FailedToStart before its process is even launched.
webhooksClient.WithEnvironment("CallBackUrl", webhooksClient.GetEndpoint("http"));

// ── IdentityService: client redirect URI base URLs ────────────────────────────
// NOTE: Injecting *any* endpoint reference from rainshineWeb/adminWeb/driverWeb/
// webhooksClient into identityApi here creates a genuine circular dependency in
// the DCP resource graph: those services already depend on identityApi (via
// Identity__BaseUrl/Identity__Url/IdentityUrl above), so if identityApi in turn
// depends on *their* endpoints, DCP can never resolve a valid start order and
// silently leaves both identity-api (and anything WaitFor'ing on it, e.g.
// chat-api) stuck in NotReady/never-created - they never even appear as OS
// processes. Each of these projects' dev-mode "http" launch-profile port is
// fixed/static (Admin.Web:53830, Driver.Web:53833, Webhooks.Web:37820,
// RainShineStore.Web:37810 http / 20708 https - see their launchSettings.json),
// so use those static URLs directly instead of GetEndpoint() to break the cycle.
identityApi
    .WithEnvironment("Clients__WebApp__BaseUrl", "http://localhost:37810")
    .WithEnvironment("Clients__WebApp__BaseUrlHttps", "https://localhost:20708")
    .WithEnvironment("Clients__AdminWeb__BaseUrl", "http://localhost:53830")
    .WithEnvironment("Clients__DriverWeb__BaseUrl", "http://localhost:53833")
    .WithEnvironment("Clients__WebhooksClient__BaseUrl", "http://localhost:37820");

static bool ShouldUseHttpForEndpoints()
{
    // Most projects in this solution (identity-api included) only define an
    // "http" launch profile, not "https". Defaulting to "https" here would make
    // DCP fail to resolve identity-api's own endpoint (and everything wired to
    // it) whenever this env var isn't explicitly set - which is always the case
    // when launching from Visual Studio. So default to "http" and only opt in
    // to "https" endpoints when explicitly requested.
    const string EnvVarName = "RAINSHINESTORE_USE_HTTPS_ENDPOINTS";
    var envValue = Environment.GetEnvironmentVariable(EnvVarName);

    return !(int.TryParse(envValue, out int result) && result == 1);
}

builder.Build().Run();

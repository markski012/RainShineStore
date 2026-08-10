using RainShineStore.AppHost;

var builder = DistributedApplication.CreateBuilder(args);
builder.AddForwardedHeaders();

// RabbitMQ for event messaging - local dev runs in Docker container
var rabbitMq = builder.AddRabbitMQ("eventbus")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithManagementPlugin()
    .WithDataVolume("rabbitmq-data");

var redis = builder.AddRedis("redis");

var sqlServer = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("sqlserver-data");

var catalogDb = sqlServer.AddDatabase("catalogdb");
var orderDb = sqlServer.AddDatabase("orderingdb");
var webhooksDb = sqlServer.AddDatabase("webhooksdb");
// Resource name "admindb" maps to the real "RsstorEntities" database used in production.
var adminDb = sqlServer.AddDatabase("admindb", "RsstorEntities");
var deliveryDb = sqlServer.AddDatabase("deliverydb");
var identityDb = sqlServer.AddDatabase("identitydb");

var storageBaseUrl = builder.Configuration["CloudStorage:BaseUrl"];
var storageBucketName = builder.Configuration["CloudStorage:BucketName"] ?? "rainshine-products";

var launchProfileName = ShouldUseHttpForEndpoints() ? "http" : "https";

// ── IdentityService — runs locally in dev via Aspire ─────────────────────────
// In production the deployed https://auth.rsmits.it is used instead.
var identityApi = builder.AddProject<Projects.IdentityService_Api>("identity-api")
    .WithReference(identityDb)
    .WaitFor(identityDb)
    .WithHttpHealthCheck("/health/ready");

var identityEndpoint = identityApi.GetEndpoint(launchProfileName);

var apiService = builder.AddProject<Projects.RainShineStore_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

var basketApi = builder.AddProject<Projects.Basket_Api>("basket-api")
    .WithReference(rabbitMq)
    .WithReference(redis)
    .WaitFor(rabbitMq)
    .WithEnvironment("Identity__Url", identityEndpoint);

var catalogApi = builder.AddProject<Projects.Catalog_Api>("catalog-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(catalogDb).WaitFor(catalogDb)
    .WithHttpHealthCheck("/health/ready")
    .WithEnvironment("CloudStorage__BaseUrl", storageBaseUrl)
    .WithEnvironment("CloudStorage__BucketName", storageBucketName)
    .WithEnvironment("Identity__Url", identityEndpoint);

var searchServiceApi = builder.AddProject<Projects.SearchService_Api>("searchservice-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(catalogApi)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Url", identityEndpoint);

var orderingApi = builder.AddProject<Projects.Ordering_Api>("ordering-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(orderDb).WaitFor(orderDb)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("Identity__Url", identityEndpoint);

var adminApi = builder.AddProject<Projects.Admin_Api>("admin-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(adminDb).WaitFor(adminDb)
    .WithEnvironment("Identity__Url", identityEndpoint);

var adminWeb = builder.AddProject<Projects.Admin_Web>("admin-web")
    .WithReference(adminApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

var deliveryApi = builder.AddProject<Projects.Delivery_Api>("delivery-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(deliveryDb).WaitFor(deliveryDb)
    .WithEnvironment("Identity__Url", identityEndpoint);

var driverWeb = builder.AddProject<Projects.Driver_Web>("driver-web")
    .WithReference(deliveryApi)
    .WithReference(adminApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

var gatewayService = builder.AddProject<Projects.GatewayService_Api>("gatewayservice-api")
    .WithReference(catalogApi)
    .WithReference(orderingApi)
    .WithReference(searchServiceApi)
    .WithExternalHttpEndpoints();

// ── Storefront ────────────────────────────────────────────────────────────────
var rainshineWeb = builder.AddProject<Projects.RainShineStore_Web>("webfrontend")
    .WithReference(catalogApi)
    .WithReference(basketApi)
    .WithReference(orderingApi)
    .WithReference(searchServiceApi).WaitFor(searchServiceApi)
    .WithEnvironment("Identity__BaseUrl", identityEndpoint)
    .WithExternalHttpEndpoints();

// ── Webhooks ──────────────────────────────────────────────────────────────────
var webhooksApi = builder.AddProject<Projects.Webhooks_Api>("webhooks-api")
    .WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(webhooksDb).WaitFor(webhooksDb)
    .WithEnvironment("IdentityUrl", identityEndpoint)
    .WithEnvironment("WebhookSecurity__AllowPrivateWebhookUrls", "true")
    .WithEnvironment("WebhookSecurity__RequireHttpsCallbackUrls", "false")
    .WithExternalHttpEndpoints();

var webhooksClient = builder.AddProject<Projects.Webhooks_Web>("webhooks-web")
    .WithReference(webhooksApi)
    .WithEnvironment("IdentityUrl", identityEndpoint)
    .WithEnvironment("WebhookClientOptions__ValidateToken", "true")
    .WithExternalHttpEndpoints();

// CallBackUrl = the webhooksclient's own base URL (used as OIDC SignedOutRedirectUri)
webhooksClient.WithEnvironment("CallBackUrl", webhooksClient.GetEndpoint(launchProfileName));

// ── IdentityService: client redirect URI base URLs ────────────────────────────
// NOTE: Injecting endpoint references from other services creates circular
// dependency issues in DCP (especially when a service lacks the requested
// launch profile). Use the Aspire-allocated URLs for services that have a
// matching profile; fall back to static config for those that don't.
identityApi
    .WithEnvironment("Clients__WebApp__BaseUrl", rainshineWeb.GetEndpoint("http"))
    .WithEnvironment("Clients__WebApp__BaseUrlHttps", rainshineWeb.GetEndpoint("https"))
    .WithEnvironment("Clients__AdminWeb__BaseUrl", adminWeb.GetEndpoint("http"))
    .WithEnvironment("Clients__AdminWeb__BaseUrlHttps", adminWeb.GetEndpoint("https"))
    .WithEnvironment("Clients__DriverWeb__BaseUrl", driverWeb.GetEndpoint("http"))
    .WithEnvironment("Clients__DriverWeb__BaseUrlHttps", driverWeb.GetEndpoint("https"))
    .WithEnvironment("Clients__WebhooksClient__BaseUrl", webhooksClient.GetEndpoint("http"))
    .WithEnvironment("Clients__WebhooksClient__BaseUrlHttps", webhooksClient.GetEndpoint("https"));

static bool ShouldUseHttpForEndpoints()
{
    const string EnvVarName = "RAINSHINESTORE_USE_HTTP_ENDPOINTS";
    var envValue = Environment.GetEnvironmentVariable(EnvVarName);

    return int.TryParse(envValue, out int result) && result == 1;
}

builder.Build().Run();

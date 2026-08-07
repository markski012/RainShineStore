var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");

var apiService = builder.AddProject<Projects.RainShineStore_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.RainShineStore_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(apiService)
    .WaitFor(apiService);

builder.AddProject<Projects.Admin_Api>("admin-api");

builder.AddProject<Projects.Admin_Web>("admin-web");

builder.AddProject<Projects.Basket_Api>("basket-api");

builder.AddProject<Projects.Catalog_Api>("catalog-api");

builder.AddProject<Projects.Delivery_Api>("delivery-api");

builder.AddProject<Projects.Driver_Web>("driver-web");

builder.AddProject<Projects.GatewayService_Api>("gatewayservice-api");

builder.AddProject<Projects.IdentityService_Api>("identityservice-api");

builder.AddProject<Projects.Ordering_Api>("ordering-api");

builder.AddProject<Projects.OrderProcessor>("orderprocessor");

builder.AddProject<Projects.PaymentProcessor>("paymentprocessor");

builder.AddProject<Projects.SearchService_Api>("searchservice-api");

builder.AddProject<Projects.Webhooks_Api>("webhooks-api");

builder.AddProject<Projects.Webhooks_Web>("webhooks-web");

builder.Build().Run();

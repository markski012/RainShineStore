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

builder.Build().Run();

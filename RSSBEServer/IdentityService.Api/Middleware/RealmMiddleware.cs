using OpenIddict.Abstractions;
using System.Text.Json;

namespace RainShineStore.IdentityService.Api.Middleware
{
    /// <summary>
    /// Validates that clients making requests to OIDC connect endpoints belong to the
    /// configured realm. Rejects requests with a 400 if the client's registered realm
    /// does not match the server's realm configuration.
    /// </summary>
    public class RealmMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<RealmMiddleware> logger)
    {
        private static readonly PathString[] _connectPaths =
        [
            "/connect/authorize",
        "/connect/token",
        "/connect/logout",
        "/connect/introspect",
        "/connect/revoke",
    ];

        public async Task InvokeAsync(HttpContext context)
        {
            if (!IsConnectPath(context.Request.Path))
            {
                
                await next(context);
                return;
            }

            // Read client_id from form body or query string
            var clientId = context.Request.HasFormContentType
                ? context.Request.Form["client_id"].FirstOrDefault()
                : context.Request.Query["client_id"].FirstOrDefault();

            if (string.IsNullOrEmpty(clientId))
            {
                await next(context);
                return;
            }

            // Look up the client application
            var applicationManager = context.RequestServices
                .GetService<IOpenIddictApplicationManager>();

            if (applicationManager is null)
            {
                await next(context);
                return;
            }

            var application = await applicationManager.FindByClientIdAsync(clientId);
            if (application is null)
            {
                await next(context);
                return;
            }

            // Check the realm stored in the application's Properties
            var properties = await applicationManager.GetPropertiesAsync(application);
            if (!properties.TryGetValue("realm", out var realmElement))
            {
                // No realm property — legacy client, allow through
                await next(context);
                return;
            }

            var clientRealm = realmElement.ValueKind == JsonValueKind.String
                ? realmElement.GetString()
                : realmElement.ToString();

            var serverRealm = configuration["Realms:Default"] ?? "ersmits";

            if (!string.Equals(clientRealm, serverRealm, StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning(
                    "Realm mismatch: client {ClientId} is registered for realm '{ClientRealm}' " +
                    "but this server is realm '{ServerRealm}'.",
                    clientId, clientRealm, serverRealm);

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(
                    """{"error":"invalid_client","error_description":"This client is not registered for the requested realm."}""");
                return;
            }

            await next(context);
        }

        private static bool IsConnectPath(PathString path)
        {
            foreach (var p in _connectPaths)
                if (path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}

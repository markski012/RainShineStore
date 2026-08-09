using Grpc.Core;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace RainShineStore.Basket.Api.Extensions
{
    internal static class ServerCallContextIdentityExtensions
    {
        public static string? GetUserIdentity(this ServerCallContext context)
        {
            var user = context.GetHttpContext().User;

            // Try "sub" claim directly, then the ASP.NET Core remapped name
            var claimUserId = user.FindFirst("sub")?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!string.IsNullOrEmpty(claimUserId))
                return claimUserId;

            // Fallback: decode the validated JWT directly to get the sub claim.
            // The token has already been verified by the JWT Bearer middleware so it's safe to trust.
            var authHeader = context.GetHttpContext()?.Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var jwt = authHeader["Bearer ".Length..].Trim();
                var parts = jwt.Split('.');
                if (parts.Length >= 2)
                {
                    try
                    {
                        var payload = parts[1].Replace('-', '+').Replace('_', '/');
                        payload += (payload.Length % 4) switch { 2 => "==", 3 => "=", _ => "" };
                        var bytes = Convert.FromBase64String(payload);
                        var json = Encoding.UTF8.GetString(bytes);
                        using var doc = JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("sub", out var sub))
                        {
                            var subValue = sub.GetString();
                            if (!string.IsNullOrEmpty(subValue))
                                return subValue;
                        }
                    }
                    catch { /* ignore decode errors */ }
                }
            }

            // Final fallback to metadata
            var metadata = context.RequestHeaders.GetValue("user-id");
            return metadata;
        }

        public static string? GetUserName(this ServerCallContext context) => context.GetHttpContext().User.FindFirst(x => x.Type == ClaimTypes.Name)?.Value;
    }
}

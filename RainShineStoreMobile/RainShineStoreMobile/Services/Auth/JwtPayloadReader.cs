using System.Text.Json;

namespace RainShineStoreMobile.Services.Auth;

/// <summary>
/// Reads claims out of a JWT's payload segment without validating the signature -
/// validation already happened server-side when the token was issued/accepted; this
/// is only used to read "sub"/"name" so the mobile client can populate fields (like
/// order buyer identity) that Ordering.Api's CreateOrderRequest expects in the body
/// rather than deriving them from the bearer token itself.
/// </summary>
public static class JwtPayloadReader
{
    public static IReadOnlyDictionary<string, JsonElement> ReadClaims(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length < 2)
        {
            return new Dictionary<string, JsonElement>();
        }

        var payload = parts[1];
        var padded = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=')
            .Replace('-', '+').Replace('_', '/');

        var bytes = Convert.FromBase64String(padded);
        var claims = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(bytes);
        return claims ?? new Dictionary<string, JsonElement>();
    }

    public static string? GetString(this IReadOnlyDictionary<string, JsonElement> claims, string claimName) =>
        claims.TryGetValue(claimName, out var value) ? value.GetString() : null;
}

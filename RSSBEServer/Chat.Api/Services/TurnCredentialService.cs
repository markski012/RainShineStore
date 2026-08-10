using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace RainShineStore.Chat.Api.Services;

public record IceServerCredential(string[] Urls, string Username, string Credential, int TtlSeconds);

/// <summary>
/// Mints short-lived TURN credentials from the shared secret configured in Coturn
/// (turnserver.conf's static-auth-secret / infra/coturn/.env's COTURN_STATIC_AUTH_SECRET),
/// following the standard TURN REST API convention so we never hand out long-lived
/// TURN passwords to chat clients.
/// </summary>
public class TurnCredentialService(IOptions<CoturnOptions> options)
{
    private readonly CoturnOptions _options = options.Value;

    public IceServerCredential CreateCredential(string userId)
    {
        if (string.IsNullOrWhiteSpace(_options.StaticAuthSecret))
        {
            throw new InvalidOperationException(
                "Coturn:StaticAuthSecret is not configured. Set it to match infra/coturn/.env's COTURN_STATIC_AUTH_SECRET.");
        }

        var expiryUnixSeconds = DateTimeOffset.UtcNow.AddSeconds(_options.CredentialTtlSeconds).ToUnixTimeSeconds();

        // TURN REST API username format: "<expiry-timestamp>:<user-id>"
        var username = $"{expiryUnixSeconds}:{userId}";

        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(_options.StaticAuthSecret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(username));
        var credential = Convert.ToBase64String(hash);

        return new IceServerCredential(_options.Urls, username, credential, _options.CredentialTtlSeconds);
    }
}

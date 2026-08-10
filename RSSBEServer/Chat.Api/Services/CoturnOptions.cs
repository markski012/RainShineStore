namespace RainShineStore.Chat.Api.Services;

public class CoturnOptions
{
    /// <summary>
    /// The realm configured in Coturn's turnserver.conf (COTURN_REALM).
    /// </summary>
    public string Realm { get; set; } = string.Empty;

    /// <summary>
    /// Must match COTURN_STATIC_AUTH_SECRET in infra/coturn/.env — used to mint
    /// short-lived TURN REST API credentials (see
    /// https://datatracker.ietf.org/doc/html/draft-uberti-behave-turn-rest-00).
    /// </summary>
    public string StaticAuthSecret { get; set; } = string.Empty;

    /// <summary>
    /// Public host:port(s) clients should connect to, e.g. "turn:turn.rainshine.it:3478".
    /// </summary>
    public string[] Urls { get; set; } = [];

    public int CredentialTtlSeconds { get; set; } = 3600;
}

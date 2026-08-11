namespace RainShineStoreMobile.Configuration;

/// <summary>
/// Base URLs for the backend services this app talks to. In production these
/// point at the deployed https://auth.rsmits.it (Identity) and the gateway/API
/// hosts; for local development they point at the Aspire AppHost's dev ports
/// (see RainShineStore.AppHost/AppHost.cs).
///
/// Android emulators cannot resolve "localhost" as the host machine - they
/// need the special alias 10.0.2.2 - so <see cref="LocalhostForCurrentPlatform"/>
/// rewrites it automatically when running under DEBUG.
/// </summary>
public static class AppSettings
{
    // ── IdentityService — issues OIDC tokens for the "maui" public client ───────
    // Port matches RSSBEServer/IdentityService.Api/Properties/launchSettings.json ("http" profile).
    public static string IdentityBaseUrl { get; set; } = LocalhostForCurrentPlatform("http://localhost:37528");

    // ── GatewayService.Api — YARP BFF fronting Catalog.Api + Ordering.Api ──────
    // Port matches RSSBEServer/GatewayService.Api/Properties/launchSettings.json ("http" profile).
    public static string GatewayBaseUrl { get; set; } = LocalhostForCurrentPlatform("http://localhost:32738");

    // ── Basket.Api — gRPC-only, called directly (not proxied by the gateway) ──
    // Port matches RSSBEServer/Basket.Api/Properties/launchSettings.json ("http" profile).
    public static string BasketGrpcBaseUrl { get; set; } = LocalhostForCurrentPlatform("http://localhost:20308");

    // ── OIDC "maui" client (see IdentityService.Api's OpenIddictSeedWorker) ────
    public const string ClientId = "maui";
    public const string RedirectUri = "rainshine://callback";
    public const string PostLogoutRedirectUri = "rainshine://logout";
    public static readonly string[] Scopes = ["openid", "profile", "email", "orders", "basket", "offline_access"];

    // Windows has no OS-level custom URI scheme activation wired up (and MAUI's
    // WebAuthenticator doesn't support Windows at all), so the "maui" client
    // registers a loopback redirect URI too (see OpenIddictSeedWorker) - the
    // Windows head runs a local HttpListener on this exact address to catch the
    // authorization-code redirect instead (see OidcAuthService/WindowsLoopbackAuthenticator).
    public const string WindowsLoopbackRedirectUri = "http://localhost:7892/callback/";

    public static string RedirectUriForCurrentPlatform =>
#if WINDOWS
        WindowsLoopbackRedirectUri;
#else
        RedirectUri;
#endif

    /// <summary>
    /// Rewrites "localhost"/"127.0.0.1" to the Android emulator's host-loopback
    /// alias (10.0.2.2) when running on Android so dev builds can reach the
    /// AppHost's locally-bound ports without additional configuration. No-op on
    /// iOS/MacCatalyst/Windows, and no-op in Release (production URLs are real
    /// hostnames, not localhost).
    /// </summary>
    public static string LocalhostForCurrentPlatform(string url)
    {
#if DEBUG && ANDROID
        return url.Replace("localhost", "10.0.2.2", StringComparison.OrdinalIgnoreCase)
                   .Replace("127.0.0.1", "10.0.2.2", StringComparison.OrdinalIgnoreCase);
#else
        return url;
#endif
    }
}

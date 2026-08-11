using Microsoft.Extensions.Logging;
using RainShineStoreMobile.Configuration;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace RainShineStoreMobile.Services.Auth;

/// <summary>
/// Implements OIDC Authorization Code + PKCE against IdentityService.Api's
/// OpenIddict server, using the "maui" public client (see
/// IdentityService.Api's OpenIddictSeedWorker for its registration: PKCE
/// required, redirect URI "rainshine://callback", scopes openid/profile/email/
/// orders/basket/offline_access).
///
/// The interactive leg is delegated to <see cref="WebAuthenticator"/>, which
/// opens the system browser (Chrome Custom Tabs / SFSafariViewController) so
/// the user's credentials never pass through in-app code - satisfying the
/// OAuth 2.0 "AppAuth" best-practice for native apps.
/// </summary>
public sealed class OidcAuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    private readonly TokenStore _tokenStore;
    private readonly ILogger<OidcAuthService> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public OidcAuthService(HttpClient httpClient, TokenStore tokenStore, ILogger<OidcAuthService> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress ??= new Uri(AppSettings.IdentityBaseUrl);
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public TokenSet? CurrentTokens { get; private set; }

    public async Task<bool> TryRestoreSessionAsync()
    {
        CurrentTokens = await _tokenStore.LoadAsync();
        return CurrentTokens is not null;
    }

    public async Task<TokenSet> SignInAsync(CancellationToken ct = default)
    {
        var codeVerifier = GenerateCodeVerifier();
        var codeChallenge = ComputeCodeChallenge(codeVerifier);
        var state = Guid.NewGuid().ToString("N");

        var authorizeUrl = BuildAuthorizeUrl(codeChallenge, state);

        IReadOnlyDictionary<string, string> authResultProperties;
#if WINDOWS
        // WebAuthenticator has no Windows implementation ("This implementation
        // of WebAuthenticator does not support windows") - fall back to a
        // loopback HTTP listener instead (RFC 8252), matching the "maui"
        // client's extra redirect URI registered for exactly this purpose.
        authResultProperties = await Platforms.Windows.WindowsLoopbackAuthenticator.AuthenticateAsync(
            new Uri(authorizeUrl), AppSettings.RedirectUriForCurrentPlatform, ct);
#else
        var authResult = await WebAuthenticator.Default.AuthenticateAsync(
            new WebAuthenticatorOptions
            {
                Url = new Uri(authorizeUrl),
                CallbackUrl = new Uri(AppSettings.RedirectUriForCurrentPlatform),
                PrefersEphemeralWebBrowserSession = true,
            });
        authResultProperties = authResult.Properties;
#endif

        if (!authResultProperties.TryGetValue("state", out var returnedState) || returnedState != state)
        {
            throw new InvalidOperationException("OIDC 'state' mismatch - possible CSRF, aborting sign-in.");
        }

        if (!authResultProperties.TryGetValue("code", out var code) || string.IsNullOrEmpty(code))
        {
            throw new InvalidOperationException("IdentityService did not return an authorization code.");
        }

        var tokens = await ExchangeCodeForTokensAsync(code, codeVerifier, ct);
        CurrentTokens = tokens;
        await _tokenStore.SaveAsync(tokens);
        return tokens;
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken ct = default)
    {
        if (CurrentTokens is null)
        {
            await TryRestoreSessionAsync();
        }

        if (CurrentTokens is null)
        {
            return null;
        }

        if (!CurrentTokens.IsExpired)
        {
            return CurrentTokens.AccessToken;
        }

        await _refreshLock.WaitAsync(ct);
        try
        {
            // Re-check after acquiring the lock in case another caller already refreshed.
            if (CurrentTokens is not null && !CurrentTokens.IsExpired)
            {
                return CurrentTokens.AccessToken;
            }

            if (CurrentTokens?.RefreshToken is null)
            {
                return null;
            }

            var refreshed = await RefreshAsync(CurrentTokens.RefreshToken, ct);
            CurrentTokens = refreshed;
            await _tokenStore.SaveAsync(refreshed);
            return refreshed.AccessToken;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Token refresh failed; the user will need to sign in again.");
            CurrentTokens = null;
            _tokenStore.Clear();
            return null;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public Task SignOutAsync(CancellationToken ct = default)
    {
        CurrentTokens = null;
        _tokenStore.Clear();
        return Task.CompletedTask;
    }

    private static string BuildAuthorizeUrl(string codeChallenge, string state)
    {
        var scope = Uri.EscapeDataString(string.Join(' ', AppSettings.Scopes));
        return $"{AppSettings.IdentityBaseUrl.TrimEnd('/')}/connect/authorize" +
               $"?client_id={AppSettings.ClientId}" +
               $"&response_type=code" +
               $"&redirect_uri={Uri.EscapeDataString(AppSettings.RedirectUriForCurrentPlatform)}" +
               $"&scope={scope}" +
               $"&code_challenge={codeChallenge}" +
               $"&code_challenge_method=S256" +
               $"&state={state}";
    }

    private async Task<TokenSet> ExchangeCodeForTokensAsync(string code, string codeVerifier, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = AppSettings.ClientId,
            ["code"] = code,
            ["redirect_uri"] = AppSettings.RedirectUriForCurrentPlatform,
            ["code_verifier"] = codeVerifier,
        };

        return await PostTokenRequestAsync(form, ct);
    }

    private async Task<TokenSet> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = AppSettings.ClientId,
            ["refresh_token"] = refreshToken,
        };

        return await PostTokenRequestAsync(form, ct);
    }

    private async Task<TokenSet> PostTokenRequestAsync(Dictionary<string, string> form, CancellationToken ct)
    {
        using var response = await _httpClient.PostAsync(
            "/connect/token", new FormUrlEncodedContent(form), ct);

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Empty token response from IdentityService.");

        return new TokenSet(
            payload.AccessToken,
            payload.RefreshToken,
            payload.IdToken,
            DateTimeOffset.UtcNow.AddSeconds(payload.ExpiresIn));
    }

    private static string GenerateCodeVerifier()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncode(bytes);
    }

    private static string ComputeCodeChallenge(string codeVerifier)
    {
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("id_token")]
        public string? IdToken { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}

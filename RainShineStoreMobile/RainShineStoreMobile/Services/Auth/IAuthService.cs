namespace RainShineStoreMobile.Services.Auth;

public interface IAuthService
{
    /// <summary>Currently cached tokens, if the user is signed in and they haven't been cleared.</summary>
    TokenSet? CurrentTokens { get; }

    /// <summary>Restores a previously-persisted session (if any) without prompting the user.</summary>
    Task<bool> TryRestoreSessionAsync();

    /// <summary>Runs the interactive Authorization Code + PKCE flow via the system browser.</summary>
    Task<TokenSet> SignInAsync(CancellationToken ct = default);

    /// <summary>Returns a valid (non-expired) access token, refreshing it first if needed.</summary>
    Task<string?> GetAccessTokenAsync(CancellationToken ct = default);

    Task SignOutAsync(CancellationToken ct = default);
}

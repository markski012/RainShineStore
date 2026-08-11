using System.Text.Json;

namespace RainShineStoreMobile.Services.Auth;

/// <summary>
/// Persists OIDC tokens in the platform secure keystore (Keychain on
/// iOS/MacCatalyst, KeyStore on Android, DPAPI on Windows) via
/// <see cref="SecureStorage"/>, so the user stays signed in across app
/// restarts without re-authenticating every launch.
/// </summary>
public sealed class TokenStore
{
    private const string StorageKey = "rainshinestore.tokens";

    public async Task SaveAsync(TokenSet tokens)
    {
        var json = JsonSerializer.Serialize(tokens);
        await SecureStorage.Default.SetAsync(StorageKey, json);
    }

    public async Task<TokenSet?> LoadAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(StorageKey);
            return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<TokenSet>(json);
        }
        catch
        {
            // SecureStorage can throw if the platform keystore was reset (e.g. user
            // changed their device PIN on Android) - treat that the same as "signed out".
            return null;
        }
    }

    public void Clear()
    {
        SecureStorage.Default.Remove(StorageKey);
    }
}

namespace RainShineStoreMobile.Services.Auth;

/// <summary>Tokens issued by IdentityService.Api's OpenIddict /connect/token endpoint.</summary>
public sealed record TokenSet(
    string AccessToken,
    string? RefreshToken,
    string? IdToken,
    DateTimeOffset ExpiresAtUtc)
{
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAtUtc - TimeSpan.FromSeconds(30);
}

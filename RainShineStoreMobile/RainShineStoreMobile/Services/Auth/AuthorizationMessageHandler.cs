using System.Net.Http.Headers;

namespace RainShineStoreMobile.Services.Auth;

/// <summary>
/// Attaches a valid OAuth Bearer access token (refreshing it first if it's
/// expired) to every outgoing request. Registered on the typed HttpClients for
/// Catalog.Api/Ordering.Api (via the gateway) in MauiProgram.cs.
/// </summary>
public sealed class AuthorizationMessageHandler : DelegatingHandler
{
    private readonly IAuthService _authService;

    public AuthorizationMessageHandler(IAuthService authService)
    {
        _authService = authService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var accessToken = await _authService.GetAccessTokenAsync(ct);
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await base.SendAsync(request, ct);
    }
}

using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using RainShineStore.IdentityService.Api.Models;
using System.Collections.Immutable;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace RainShineStore.IdentityService.Api.Services
{
    public sealed class OpenIddictClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    IOpenIddictApplicationManager applicationManager,
    IOpenIddictScopeManager scopeManager)
    {
        public async Task<ClaimsPrincipal> CreateUserPrincipalAsync(
            ApplicationUser user,
            IEnumerable<string> scopes,
            CancellationToken cancellationToken = default)
        {
            var grantedScopes = NormalizeScopes(scopes);
            var identity = new ClaimsIdentity(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                Claims.Name,
                Claims.Role);

            identity.SetClaim(Claims.Subject, user.Id)
                    .SetClaim(Claims.Name, user.UserName)
                    .SetClaim(Claims.PreferredUsername, user.UserName)
                    .SetClaim("realm", user.Realm ?? "ersmits");

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                identity.SetClaim(Claims.Email, user.Email);
            }

            identity.AddClaim(new Claim(
                Claims.EmailVerified,
                user.EmailConfirmed ? "true" : "false",
                ClaimValueTypes.Boolean));

            if (!string.IsNullOrWhiteSpace(user.FirstName))
            {
                identity.SetClaim(Claims.GivenName, user.FirstName);
            }

            if (!string.IsNullOrWhiteSpace(user.LastName))
            {
                identity.SetClaim(Claims.FamilyName, user.LastName);
            }

            if (!string.IsNullOrWhiteSpace(user.Avatar))
            {
                identity.SetClaim(Claims.Picture, user.Avatar);
            }

            if (user.DateOfBirth.HasValue)
            {
                identity.SetClaim(Claims.Birthdate, user.DateOfBirth.Value.ToString("yyyy-MM-dd"));
            }

            if (grantedScopes.Contains("roles", StringComparer.Ordinal))
            {
                var roles = await userManager.GetRolesAsync(user);
                foreach (var role in roles)
                {
                    identity.AddClaim(new Claim(Claims.Role, role));
                }
            }

            identity.SetScopes(grantedScopes);
            identity.SetResources(await ResolveResourcesAsync(grantedScopes, cancellationToken));
            identity.SetDestinations(GetDestinations);

            return new ClaimsPrincipal(identity);
        }

        public async Task<ClaimsPrincipal> CreateClientPrincipalAsync(
            string clientId,
            IEnumerable<string> scopes,
            CancellationToken cancellationToken = default)
        {
            var grantedScopes = NormalizeScopes(scopes);
            var application = await applicationManager.FindByClientIdAsync(clientId, cancellationToken);
            var displayName = application is null
                ? clientId
                : await applicationManager.GetDisplayNameAsync(application, cancellationToken) ?? clientId;

            var identity = new ClaimsIdentity(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                Claims.Name,
                Claims.Role);

            identity.SetClaim(Claims.Subject, clientId)
                    .SetClaim(Claims.ClientId, clientId)
                    .SetClaim(Claims.Name, displayName);

            identity.SetScopes(grantedScopes);
            identity.SetResources(await ResolveResourcesAsync(grantedScopes, cancellationToken));
            identity.SetDestinations(static claim =>
                claim.Type is Claims.Subject or Claims.ClientId or Claims.Name
                    ? [Destinations.AccessToken]
                    : []);

            return new ClaimsPrincipal(identity);
        }

        private async Task<List<string>> ResolveResourcesAsync(
            string[] scopes,
            CancellationToken cancellationToken)
        {
            var resources = new List<string>();
            await foreach (var resource in scopeManager.ListResourcesAsync(scopes.ToImmutableArray()).WithCancellation(cancellationToken))
            {
                resources.Add(resource);
            }

            return resources;
        }

        private static string[] NormalizeScopes(IEnumerable<string> scopes)
            => scopes
                .Where(static scope => !string.IsNullOrWhiteSpace(scope))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

        private static IEnumerable<string> GetDestinations(Claim claim)
        {
            var identity = claim.Subject;
            if (identity is null)
            {
                yield break;
            }

            switch (claim.Type)
            {
                case Claims.Subject:
                    yield return Destinations.AccessToken;
                    yield return Destinations.IdentityToken;
                    yield break;

                case Claims.Name or Claims.PreferredUsername or Claims.GivenName or Claims.FamilyName or Claims.Picture or Claims.Birthdate:
                    if (identity.HasScope(Scopes.Profile))
                    {
                        yield return Destinations.AccessToken;
                        yield return Destinations.IdentityToken;
                    }
                    yield break;

                case Claims.Email or Claims.EmailVerified:
                    if (identity.HasScope(Scopes.Email))
                    {
                        yield return Destinations.AccessToken;
                        yield return Destinations.IdentityToken;
                    }
                    yield break;

                case Claims.Role:
                    if (identity.HasScope("roles"))
                    {
                        yield return Destinations.AccessToken;
                        yield return Destinations.IdentityToken;
                    }
                    yield break;

                case "realm":
                    yield return Destinations.AccessToken;
                    yield return Destinations.IdentityToken;
                    yield break;
            }
        }
    }
}

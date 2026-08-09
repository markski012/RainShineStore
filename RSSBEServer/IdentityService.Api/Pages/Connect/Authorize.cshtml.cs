using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace RainShineStore.IdentityService.Api.Pages.Connect
{
    public class AuthorizeModel(
    IOpenIddictApplicationManager applicationManager,
    IOpenIddictScopeManager scopeManager,
    UserManager<ApplicationUser> userManager,
    OpenIddictClaimsPrincipalFactory principalFactory) : PageModel
    {
        public string ApplicationName { get; set; } = string.Empty;
        public List<string> Scopes { get; set; } = [];
        public Dictionary<string, string> Parameters { get; set; } = [];

        public async Task<IActionResult> OnGetAsync()
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("OpenIddict server request not found.");

            var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            if (!result.Succeeded)
            {
                if (request.HasPromptValue("none"))
                {
                    return Forbid(
                        authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                        properties: new AuthenticationProperties(new Dictionary<string, string?>
                        {
                            [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.LoginRequired,
                            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The user is not logged in.",
                        }));
                }

                return Challenge(
                    authenticationSchemes: IdentityConstants.ApplicationScheme,
                    properties: new AuthenticationProperties { RedirectUri = Request.Path + Request.QueryString });
            }

            var application = await applicationManager.FindByClientIdAsync(request.ClientId!)
                ?? throw new InvalidOperationException($"Unknown client: {request.ClientId}");

            var consentType = await applicationManager.GetConsentTypeAsync(application);
            if (string.Equals(consentType, ConsentTypes.Implicit, StringComparison.Ordinal))
            {
                return await SignInUserAsync(request, result.Principal);
            }

            ApplicationName = await applicationManager.GetDisplayNameAsync(application) ?? request.ClientId!;

            var requestedScopes = request.GetScopes();
            await foreach (var scope in scopeManager.FindByNamesAsync(requestedScopes))
            {
                var displayName = await scopeManager.GetDisplayNameAsync(scope);
                if (!string.IsNullOrEmpty(displayName))
                    Scopes.Add(displayName);
            }

            foreach (var (key, value) in Request.Query)
                Parameters[key] = value.ToString();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string consent)
        {
            var request = HttpContext.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("OpenIddict server request not found.");

            if (consent == "deny")
            {
                return Forbid(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties(new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.AccessDenied,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The user denied the authorization request.",
                    }));
            }

            var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            if (!result.Succeeded)
                return Challenge(IdentityConstants.ApplicationScheme);

            return await SignInUserAsync(request, result.Principal);
        }

        private async Task<IActionResult> SignInUserAsync(OpenIddictRequest request, ClaimsPrincipal principal)
        {
            var user = await userManager.GetUserAsync(principal)
                ?? throw new InvalidOperationException("User not found.");

            if (!await userManager.IsEmailConfirmedAsync(user))
            {
                return Forbid(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties(new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.AccessDenied,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The user email address is not confirmed.",
                    }));
            }

            var ticket = await principalFactory.CreateUserPrincipalAsync(
                user,
                request.GetScopes(),
                HttpContext.RequestAborted);

            return SignIn(ticket, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using RainShineStore.IdentityService.Api.Models;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace RainShineStore.IdentityService.Api.Pages.Connect
{
    public class UserinfoModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        public async Task<IActionResult> OnGetAsync()
            => await BuildResponseAsync();

        public async Task<IActionResult> OnPostAsync()
            => await BuildResponseAsync();

        private async Task<IActionResult> BuildResponseAsync()
        {
            // Authenticate via the OpenIddict server scheme (validates the bearer token)
            var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            if (!result.Succeeded)
            {
                return Challenge(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties(new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidToken,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The access token is invalid or expired.",
                    }));
            }

            var subject = result.Principal?.GetClaim(Claims.Subject);
            if (string.IsNullOrEmpty(subject))
                return BadRequest();

            var user = await userManager.FindByIdAsync(subject);
            if (user is null)
            {
                return Challenge(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties(new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidToken,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "The user no longer exists.",
                    }));
            }

            var scopes = result.Principal!.GetScopes();
            var claims = new Dictionary<string, object?>
            {
                [Claims.Subject] = user.Id,
            };

            // Standard OIDC profile claims (only if profile scope was granted)
            if (scopes.Contains(OpenIddictConstants.Scopes.Profile))
            {
                if (!string.IsNullOrEmpty(user.UserName))
                {
                    claims[Claims.PreferredUsername] = user.UserName;
                    claims[Claims.Name] = user.UserName;
                }

                if (!string.IsNullOrEmpty(user.FirstName))
                {
                    claims[Claims.GivenName] = user.FirstName;
                }

                if (!string.IsNullOrEmpty(user.LastName))
                {
                    claims[Claims.FamilyName] = user.LastName;
                }

                if (!string.IsNullOrEmpty(user.Avatar))
                {
                    claims[Claims.Picture] = user.Avatar;
                }

                if (user.DateOfBirth.HasValue)
                {
                    claims[Claims.Birthdate] = user.DateOfBirth.Value.ToString("yyyy-MM-dd");
                }

                claims["updated_at"] = (long)(DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
                claims["realm"] = user.Realm ?? "ersmits";
            }

            // Email claims (only if email scope was granted)
            if (scopes.Contains(OpenIddictConstants.Scopes.Email))
            {
                if (!string.IsNullOrEmpty(user.Email))
                {
                    claims[Claims.Email] = user.Email;
                }

                claims[Claims.EmailVerified] = user.EmailConfirmed;
            }

            // Phone claims (only if phone scope was granted)
            if (scopes.Contains(OpenIddictConstants.Scopes.Phone))
            {
                if (!string.IsNullOrEmpty(user.PhoneNumber))
                {
                    claims[Claims.PhoneNumber] = user.PhoneNumber;
                }

                claims[Claims.PhoneNumberVerified] = user.PhoneNumberConfirmed;
            }

            // Role claims (only if roles scope was granted)
            if (scopes.Contains("roles"))
            {
                var roles = await userManager.GetRolesAsync(user);
                if (roles.Count > 0)
                {
                    claims[Claims.Role] = roles;
                }
            }

            return new JsonResult(claims);
        }
    }
}

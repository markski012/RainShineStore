using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OpenIddict.Abstractions;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class LogoutModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IOpenIddictTokenManager tokenManager,
    IAuditLogger auditLogger) : PageModel
    {
        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            await RevokeAndSignOutAsync();

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            await RevokeAndSignOutAsync();

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return Page();
        }

        private async Task RevokeAndSignOutAsync()
        {
            var user = await userManager.GetUserAsync(User);

            if (user is not null)
            {
                // Revoke all active access and refresh tokens for this user
                await foreach (var token in tokenManager.FindBySubjectAsync(user.Id))
                {
                    var status = await tokenManager.GetStatusAsync(token);
                    if (status is OpenIddictConstants.Statuses.Valid or OpenIddictConstants.Statuses.Inactive)
                        await tokenManager.TryRevokeAsync(token);
                }

                await auditLogger.LogAsync(
                    AuditEvent.Logout,
                    userId: user.Id,
                    userName: user.UserName,
                    ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString());
            }

            await signInManager.SignOutAsync();
        }
    }
}

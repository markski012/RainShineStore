using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.Security.Claims;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class ExternalLoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration) : PageModel
    {
        public string? Provider { get; set; }
        public string? ErrorMessage { get; set; }

        public IActionResult OnGet() => RedirectToPage("/Account/Login");

        public IActionResult OnPost(string provider, string? returnUrl = null)
        {
            var redirectUrl = Url.Page("/Account/ExternalLogin", "Callback", new { returnUrl });
            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return new ChallengeResult(provider, properties);
        }

        public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl = null, string? remoteError = null)
        {
            if (remoteError is not null)
            {
                ErrorMessage = $"Error from external provider: {remoteError}";
                return Page();
            }

            var info = await signInManager.GetExternalLoginInfoAsync();
            if (info is null) return RedirectToPage("/Account/Login");

            var result = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);
                return Redirect(MemberRedirect.GetStorefrontUrl(configuration));
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            var username = info.Principal.FindFirstValue(ClaimTypes.Name)
                ?? email.Split('@')[0];

            var user = new ApplicationUser
            {
                UserName = username,
                Email = email,
                FirstName = info.Principal.FindFirstValue(ClaimTypes.GivenName),
                LastName = info.Principal.FindFirstValue(ClaimTypes.Surname),
                EmailConfirmed = true,
                Realm = "ersmits",
            };

            var createResult = await userManager.CreateAsync(user);
            if (createResult.Succeeded)
            {
                await userManager.AddLoginAsync(user, info);
                await userManager.AddToRoleAsync(user, "User");
                await signInManager.SignInAsync(user, isPersistent: false);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);
                return Redirect(MemberRedirect.GetStorefrontUrl(configuration));
            }

            ErrorMessage = string.Join("; ", createResult.Errors.Select(e => e.Description));
            Provider = info.LoginProvider;
            return Page();
        }
    }
}

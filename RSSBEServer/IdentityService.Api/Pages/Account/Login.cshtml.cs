using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IAuditLogger auditLogger,
    RecaptchaService recaptcha,
    IConfiguration configuration) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            public string Username { get; set; } = string.Empty;

            [Required, DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            public string? ReturnUrl { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            Input.ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            if (!await recaptcha.VerifyPageAsync(this, "identity_login"))
                return Page();

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var result = await signInManager.PasswordSignInAsync(
                Input.Username, Input.Password, isPersistent: false, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var user = await userManager.FindByNameAsync(Input.Username);
                if (user is not null)
                {
                    user.LastLoginAt = DateTime.UtcNow;
                    await userManager.UpdateAsync(user);
                }

                await auditLogger.LogAsync(AuditEvent.LoginSuccess,
                    userId: user?.Id, userName: Input.Username, ipAddress: ip);

                var returnUrl = Input.ReturnUrl;
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                // Subscriber/member logins have no OIDC return trip context (e.g. they
                // came here directly), so send them straight to the storefront.
                return Redirect(MemberRedirect.GetStorefrontUrl(configuration));
            }

            if (result.RequiresTwoFactor)
                return RedirectToPage("/Account/TwoFactorLogin", new { returnUrl = Input.ReturnUrl });

            if (result.IsLockedOut)
            {
                await auditLogger.LogAsync(AuditEvent.LoginLockedOut,
                    userName: Input.Username, ipAddress: ip);
                ErrorMessage = "Your account is locked out. Please try again later.";
            }
            else if (result.IsNotAllowed)
            {
                ErrorMessage = "Please confirm your email address before logging in.";
            }
            else
            {
                await auditLogger.LogAsync(AuditEvent.LoginFailed,
                    userName: Input.Username, ipAddress: ip);
                ErrorMessage = "Invalid username or password.";
            }

            return Page();
        }
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Admin
{
    /// <summary>
    /// Dedicated sign-in page for realm administrators. Unlike the subscriber-facing
    /// /Account/Login page (which always lands members on the RainShineStore
    /// storefront), this page only accepts credentials for accounts in the "Admin"
    /// or "SuperAdmin" roles and keeps the operator inside the Identity Service's
    /// own realm administration UI.
    /// </summary>
    public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IAuditLogger auditLogger,
    RecaptchaService recaptcha) : PageModel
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

            if (!await recaptcha.VerifyPageAsync(this, "identity_admin_login"))
                return Page();

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var user = await userManager.FindByNameAsync(Input.Username)
                ?? await userManager.FindByEmailAsync(Input.Username);

            if (user is null || !await IsAdminAsync(user))
            {
                // Don't reveal whether the account exists — same generic message
                // whether the credentials are wrong or the account isn't an admin.
                await auditLogger.LogAsync(AuditEvent.LoginFailed,
                    userName: Input.Username, ipAddress: ip, detail: "Admin login rejected: not an administrator account.");
                ErrorMessage = "Invalid administrator credentials.";
                return Page();
            }

            var result = await signInManager.PasswordSignInAsync(
                user, Input.Password, isPersistent: false, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                user.LastLoginAt = DateTime.UtcNow;
                await userManager.UpdateAsync(user);

                await auditLogger.LogAsync(AuditEvent.LoginSuccess,
                    userId: user.Id, userName: user.UserName, ipAddress: ip, detail: "Administrator sign-in");

                var returnUrl = Input.ReturnUrl;
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                // Administrators stay within the realm administration UI rather than
                // being redirected out to the storefront.
                return RedirectToPage("/Admin/Users");
            }

            if (result.RequiresTwoFactor)
                return RedirectToPage("/Account/TwoFactorLogin", new { returnUrl = Input.ReturnUrl });

            if (result.IsLockedOut)
            {
                await auditLogger.LogAsync(AuditEvent.LoginLockedOut,
                    userName: Input.Username, ipAddress: ip);
                ErrorMessage = "This account is locked out. Please try again later.";
            }
            else
            {
                await auditLogger.LogAsync(AuditEvent.LoginFailed,
                    userName: Input.Username, ipAddress: ip);
                ErrorMessage = "Invalid administrator credentials.";
            }

            return Page();
        }

        private async Task<bool> IsAdminAsync(ApplicationUser user)
        {
            var roles = await userManager.GetRolesAsync(user);
            return roles.Contains("Admin") || roles.Contains("SuperAdmin");
        }
    }
}

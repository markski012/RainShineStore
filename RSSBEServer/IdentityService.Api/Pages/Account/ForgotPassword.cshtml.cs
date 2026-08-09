using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class ForgotPasswordModel(
    UserManager<ApplicationUser> userManager,
    IEmailSender emailSender,
    RecaptchaService recaptcha) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();
        public bool EmailSent { get; set; }

        public class InputModel
        {
            [Required, EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            if (!await recaptcha.VerifyPageAsync(this, "identity_forgot_password"))
                return Page();

            var user = await userManager.FindByEmailAsync(Input.Email);
            if (user is not null && await userManager.IsEmailConfirmedAsync(user))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var resetUrl = Url.Page("/Account/ResetPassword",
                    pageHandler: null,
                    values: new { token, email = Input.Email },
                    protocol: Request.Scheme)!;

                await emailSender.SendAsync(
                    Input.Email,
                    "Reset your Rain & Shine password",
                    $"<p>Click <a href='{resetUrl}'>here</a> to reset your password.</p><p>If you didn't request this, ignore this email.</p>");
            }

            EmailSent = true;
            return Page();
        }
    }
}

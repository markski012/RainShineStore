using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class ResendConfirmationModel(
    UserManager<ApplicationUser> userManager,
    IEmailSender emailSender,
    LinkGenerator linkGenerator,
    RecaptchaService recaptcha) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public bool EmailSent { get; private set; }
        public string? ErrorMessage { get; private set; }

        public class InputModel
        {
            [Required, EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            if (!await recaptcha.VerifyPageAsync(this, "identity_resend_confirmation"))
                return Page();

            var user = await userManager.FindByEmailAsync(Input.Email);

            // Always return "sent" to prevent email enumeration
            if (user is null || user.EmailConfirmed)
            {
                EmailSent = true;
                return Page();
            }

            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Uri.EscapeDataString(token);
            var confirmUrl = linkGenerator.GetUriByPage(
                HttpContext,
                page: "/Account/ConfirmEmail",
                handler: null,
                values: new { userId = user.Id, token = encodedToken }) ?? string.Empty;

            await emailSender.SendAsync(
                user.Email!,
                "Confirm your email",
                $"<p>Click the link below to confirm your email address:</p>" +
                $"<p><a href='{confirmUrl}'>Confirm email</a></p>" +
                $"<p>If you didn't request this, you can ignore this email.</p>");

            EmailSent = true;
            return Page();
        }
    }
}

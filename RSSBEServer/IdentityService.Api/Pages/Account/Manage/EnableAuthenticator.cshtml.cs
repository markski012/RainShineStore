using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

namespace RainShineStore.IdentityService.Api.Pages.Account.Manage
{
    [Authorize]
    public class EnableAuthenticatorModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();
        public string? SharedKey { get; set; }
        public string? AuthenticatorUri { get; set; }
        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required, StringLength(7, MinimumLength = 6)]
            public string Code { get; set; } = string.Empty;
        }

        public async Task OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null) return;
            await LoadSharedKeyAndQrCodeUriAsync(user);
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null) return Challenge();

            if (!ModelState.IsValid)
            {
                await LoadSharedKeyAndQrCodeUriAsync(user);
                return Page();
            }

            var code = Input.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
            var isValid = await userManager.VerifyTwoFactorTokenAsync(
                user, userManager.Options.Tokens.AuthenticatorTokenProvider, code);

            if (!isValid)
            {
                await LoadSharedKeyAndQrCodeUriAsync(user);
                ErrorMessage = "Invalid verification code.";
                return Page();
            }

            await userManager.SetTwoFactorEnabledAsync(user, true);
            SuccessMessage = "Authenticator app verified and two-factor authentication is now enabled.";
            return Page();
        }

        private async Task LoadSharedKeyAndQrCodeUriAsync(ApplicationUser user)
        {
            var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(unformattedKey))
            {
                await userManager.ResetAuthenticatorKeyAsync(user);
                unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
            }

            SharedKey = FormatKey(unformattedKey!);
            var email = await userManager.GetEmailAsync(user) ?? user.UserName ?? "user";
            AuthenticatorUri = GenerateQrCodeUri(email, unformattedKey!);
        }

        private static string FormatKey(string unformattedKey)
        {
            var result = new StringBuilder();
            int currentPosition = 0;
            while (currentPosition + 4 < unformattedKey.Length)
            {
                result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
                currentPosition += 4;
            }
            if (currentPosition < unformattedKey.Length)
                result.Append(unformattedKey.AsSpan(currentPosition));
            return result.ToString().ToLowerInvariant();
        }

        private static string GenerateQrCodeUri(string email, string unformattedKey)
            => $"otpauth://totp/{UrlEncoder.Default.Encode("Rain & Shine")}:{UrlEncoder.Default.Encode(email)}?secret={unformattedKey}&issuer={UrlEncoder.Default.Encode("Rain & Shine")}&digits=6";
    }
}

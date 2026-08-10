using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class TwoFactorLoginModel(
    SignInManager<ApplicationUser> signInManager,
    RecaptchaService recaptcha,
    IConfiguration configuration) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();
        public string? ReturnUrl { get; set; }
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(7, MinimumLength = 6)]
            [DataType(DataType.Text)]
            public string TwoFactorCode { get; set; } = string.Empty;
            public bool RememberMachine { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null) return RedirectToPage("/Account/Login");
            ReturnUrl = returnUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            if (!ModelState.IsValid) return Page();

            if (!await recaptcha.VerifyPageAsync(this, "identity_two_factor"))
                return Page();

            var code = Input.TwoFactorCode.Replace(" ", string.Empty).Replace("-", string.Empty);
            var result = await signInManager.TwoFactorAuthenticatorSignInAsync(code, false, Input.RememberMachine);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);
                return Redirect(MemberRedirect.GetStorefrontUrl(configuration));
            }

            ErrorMessage = "Invalid authenticator code.";
            return Page();
        }
    }
}

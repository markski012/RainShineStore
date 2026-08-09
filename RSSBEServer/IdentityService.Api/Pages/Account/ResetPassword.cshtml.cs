using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class ResetPasswordModel(
    UserManager<ApplicationUser> userManager,
    RecaptchaService recaptcha) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();
        public bool Success { get; set; }
        public List<string> Errors { get; set; } = [];

        public class InputModel
        {
            [Required, EmailAddress]
            public string Email { get; set; } = string.Empty;
            [Required]
            public string Token { get; set; } = string.Empty;
            [Required, MinLength(6), DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
            [Compare(nameof(Password)), DataType(DataType.Password)]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? token = null, string? email = null)
        {
            Input.Token = token ?? string.Empty;
            Input.Email = email ?? string.Empty;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            if (!await recaptcha.VerifyPageAsync(this, "identity_reset_password"))
                return Page();

            var user = await userManager.FindByEmailAsync(Input.Email);
            if (user is null) { Success = true; return Page(); }

            var result = await userManager.ResetPasswordAsync(user, Input.Token, Input.Password);
            if (result.Succeeded)
                Success = true;
            else
                Errors = result.Errors.Select(e => e.Description).ToList();

            return Page();
        }
    }
}

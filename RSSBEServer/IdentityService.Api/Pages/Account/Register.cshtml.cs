using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;
using RainShineStore.IdentityService.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    IAuditLogger auditLogger,
    RecaptchaService recaptcha) : PageModel
    {
        [BindProperty]
        public InputModel Input { get; set; } = new();

        public List<string> ErrorMessages { get; set; } = [];

        public class InputModel
        {
            public string? FirstName { get; set; }
            public string? LastName { get; set; }

            [Required, EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            public string Username { get; set; } = string.Empty;

            [Required, MinLength(6), DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Compare(nameof(Password)), DataType(DataType.Password)]
            public string ConfirmPassword { get; set; } = string.Empty;

            public string? ReturnUrl { get; set; }
        }

        public void OnGet(string? returnUrl = null)
        {
            Input.ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ErrorMessages = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return Page();
            }

            if (!await recaptcha.VerifyPageAsync(this, "identity_register"))
            {
                ErrorMessages = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Username,
                Email = Input.Email,
                FirstName = Input.FirstName,
                LastName = Input.LastName,
                Realm = "ersmits",
                EmailConfirmed = true,
            };

            var result = await userManager.CreateAsync(user, Input.Password);

            if (!result.Succeeded)
            {
                ErrorMessages = result.Errors.Select(e => e.Description).ToList();
                return Page();
            }

            await auditLogger.LogAsync(AuditEvent.Registered,
                userId: user.Id,
                userName: user.UserName,
                ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString());

            return RedirectToPage("/Account/Login",
                new { returnUrl = Input.ReturnUrl });
        }
    }
}

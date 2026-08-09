using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class RegisterConfirmationModel : PageModel
    {
        public string Email { get; private set; } = string.Empty;
        public string? ReturnUrl { get; private set; }

        public IActionResult OnGet(string? email, string? returnUrl = null)
        {
            if (string.IsNullOrEmpty(email))
                return RedirectToPage("/Account/Register");

            Email = email;
            ReturnUrl = returnUrl;
            return Page();
        }
    }
}

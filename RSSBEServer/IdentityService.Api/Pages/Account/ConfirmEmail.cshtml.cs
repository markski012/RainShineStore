using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Pages.Account
{
    public class ConfirmEmailModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        public bool IsSuccess { get; private set; }
        public string? ErrorMessage { get; private set; }

        public async Task<IActionResult> OnGetAsync(string? userId, string? token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            {
                ErrorMessage = "Invalid confirmation link.";
                return Page();
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user is null)
            {
                // Don't reveal that the user doesn't exist
                IsSuccess = true;
                return Page();
            }

            // Decode the token (it was base64url-encoded when sent in the email)
            var decodedToken = Uri.UnescapeDataString(token);
            var result = await userManager.ConfirmEmailAsync(user, decodedToken);

            if (result.Succeeded)
            {
                IsSuccess = true;
            }
            else
            {
                ErrorMessage = string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return Page();
        }
    }
}

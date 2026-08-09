using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Pages.Account.Manage
{
    [Authorize]
    public class Disable2faModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null) return Challenge();
            if (!await userManager.GetTwoFactorEnabledAsync(user))
                return RedirectToPage("/Account/Manage/Index");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null) return Challenge();

            var result = await userManager.SetTwoFactorEnabledAsync(user, false);
            if (!result.Succeeded)
            {
                ErrorMessage = "Unexpected error disabling 2FA.";
                return Page();
            }

            return RedirectToPage("/Account/Manage/Index");
        }
    }
}

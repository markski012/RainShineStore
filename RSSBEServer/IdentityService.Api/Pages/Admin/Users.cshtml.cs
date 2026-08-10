using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Pages.Admin
{
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class UsersModel(UserManager<ApplicationUser> userManager) : PageModel
    {
        public List<UserViewModel> Users { get; set; } = [];

        public class UserViewModel
        {
            public string Id { get; set; } = string.Empty;
            public string? UserName { get; set; }
            public string? Email { get; set; }
            public string? FirstName { get; set; }
            public string? LastName { get; set; }
            public string? Realm { get; set; }
            public bool TwoFactorEnabled { get; set; }
            public List<string> Roles { get; set; } = [];
        }

        public async Task OnGetAsync()
        {
            var users = userManager.Users.ToList();
            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);
                Users.Add(new UserViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Realm = user.Realm,
                    TwoFactorEnabled = user.TwoFactorEnabled,
                    Roles = [.. roles],
                });
            }
        }
    }
}

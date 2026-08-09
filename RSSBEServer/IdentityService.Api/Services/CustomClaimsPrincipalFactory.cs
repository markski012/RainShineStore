using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RainShineStore.IdentityService.Api.Models;
using System.Security.Claims;

namespace RainShineStore.IdentityService.Api.Services
{
    public class CustomClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> optionsAccessor)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, optionsAccessor)
    {
        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            identity.AddClaim(new Claim("realm", user.Realm ?? "ersmits"));
            if (user.FirstName is not null)
                identity.AddClaim(new Claim(ClaimTypes.GivenName, user.FirstName));
            if (user.LastName is not null)
                identity.AddClaim(new Claim(ClaimTypes.Surname, user.LastName));
            return identity;
        }
    }
}

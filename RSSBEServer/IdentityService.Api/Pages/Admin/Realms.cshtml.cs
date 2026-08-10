using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using RainShineStore.IdentityService.Api.Data;
using RainShineStore.IdentityService.Api.Models;

namespace RainShineStore.IdentityService.Api.Pages.Admin
{
    /// <summary>
    /// Realm administrator UI: shows every realm configured for this Identity Service
    /// (bound from the "Realms" configuration section) together with the number of
    /// subscriber accounts currently provisioned under each realm.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class RealmsModel(ApplicationDbContext db, IOptionsSnapshot<RealmOptions> realmOptions) : PageModel
    {
        public string DefaultRealm { get; private set; } = "ersmits";
        public List<RealmRow> Realms { get; private set; } = [];

        public class RealmRow
        {
            public string Key { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public List<string> Audiences { get; set; } = [];
            public int UserCount { get; set; }
            public bool IsDefault { get; set; }
        }

        public void OnGet()
        {
            var options = realmOptions.Value;

            // Fall back to a single implicit "ersmits" realm if none are configured,
            // matching the ApplicationUser.Realm default used at registration time.
            var configuredRealms = options.Realms.Count > 0
                ? options.Realms
                : new Dictionary<string, RealmConfig>
                {
                    ["ersmits"] = new RealmConfig { DisplayName = "eRSMITS (default)" },
                };

            var counts = db.Users
                .GroupBy(u => u.Realm ?? "ersmits")
                .ToDictionary(g => g.Key, g => g.Count());

            Realms = [.. configuredRealms.Select(kvp => new RealmRow
            {
                Key = kvp.Key,
                DisplayName = string.IsNullOrWhiteSpace(kvp.Value.DisplayName) ? kvp.Key : kvp.Value.DisplayName,
                Audiences = kvp.Value.Audiences,
                UserCount = counts.TryGetValue(kvp.Key, out var count) ? count : 0,
                IsDefault = kvp.Key == DefaultRealm,
            })];
        }
    }
}

using Android.App;
using Android.Content;
using Android.Content.PM;
using Microsoft.Maui.Authentication;

namespace RainShineStoreMobile;

// Catches the OS redirect back into the app after the user finishes signing in
// at IdentityService.Api's /connect/authorize page in the system browser (Chrome
// Custom Tabs). Must match the "rainshine" scheme registered as a redirect URI
// for the "maui" OpenIddict client (see IdentityService.Api's OpenIddictSeedWorker).
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(
    [Intent.ActionView],
    Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
    DataScheme = "rainshine")]
public class WebAuthenticationCallbackActivity : WebAuthenticatorCallbackActivity
{
}

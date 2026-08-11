using Foundation;
using UIKit;

namespace RainShineStoreMobile;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

	// Routes the "rainshine://callback" redirect from the system browser back
	// into WebAuthenticator once IdentityService.Api finishes the OIDC sign-in.
	public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
	{
		if (Microsoft.Maui.Authentication.WebAuthenticator.Default.OpenUrl(url))
		{
			return true;
		}

		return base.OpenUrl(app, url, options);
	}
}

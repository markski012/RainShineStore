namespace RainShineStoreMobile;

public partial class App : Application
{
	private readonly AppShell _appShell;

	public App(AppShell appShell)
	{
		InitializeComponent();
		_appShell = appShell;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(_appShell);

#if WINDOWS
		// Desktop-only window chrome (default/minimum size + Mica backdrop) - see
		// Platforms/Windows/WindowsWindowCustomizer.cs. Kept out of the mobile
		// heads entirely via #if WINDOWS rather than a runtime platform check.
		Platforms.Windows.WindowsWindowCustomizer.Apply(window);
#endif

		return window;
	}
}
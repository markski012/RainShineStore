using RainShineStoreMobile.Services.Auth;

namespace RainShineStoreMobile.Pages;

public partial class LoginPage : ContentPage
{
	private readonly IAuthService _authService;

	public LoginPage(IAuthService authService)
	{
		InitializeComponent();
		_authService = authService;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		// Silently resume a previously-persisted session (SecureStorage-backed)
		// instead of forcing the user to tap "Sign in" on every app launch.
		StatusLabel.Text = "Checking for an existing session…";
		BusyIndicator.IsRunning = true;

		var restored = await _authService.TryRestoreSessionAsync();

		BusyIndicator.IsRunning = false;
		StatusLabel.Text = string.Empty;

		if (restored)
		{
			await GoToMainAsync();
		}
	}

	private async void OnSignInClicked(object? sender, EventArgs e)
	{
		SignInButton.IsEnabled = false;
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = "Opening sign-in…";

		try
		{
			await _authService.SignInAsync();
			await GoToMainAsync();
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Sign-in failed: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
			SignInButton.IsEnabled = true;
		}
	}

	private static async Task GoToMainAsync()
	{
		await Shell.Current.GoToAsync("//Main/CatalogPage");
	}
}

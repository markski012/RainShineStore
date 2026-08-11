using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RainShineStoreMobile.Configuration;
using RainShineStoreMobile.Pages;
using RainShineStoreMobile.Services.Auth;
using RainShineStoreMobile.Services.Basket;
using RainShineStoreMobile.Services.Catalog;
using RainShineStoreMobile.Services.Ordering;

namespace RainShineStoreMobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Service discovery + resilience + OpenTelemetry (mirrors RainShineStore.ServiceDefaults).
		builder.AddServiceDefaults();

		// ── Auth ─────────────────────────────────────────────────────────────
		// IAuthService is registered as a singleton (not via AddHttpClient<T>, which
		// defaults to a transient lifetime) because it caches the current access/
		// refresh token in memory for the app's lifetime - a new instance per
		// resolution would lose that cache and force a re-login on every call.
		builder.Services.AddSingleton<TokenStore>();
		builder.Services.AddHttpClient("Identity", client =>
		{
			client.BaseAddress = new Uri(AppSettings.IdentityBaseUrl);
		});
		builder.Services.AddSingleton<IAuthService>(sp => new OidcAuthService(
			sp.GetRequiredService<IHttpClientFactory>().CreateClient("Identity"),
			sp.GetRequiredService<TokenStore>(),
			sp.GetRequiredService<ILogger<OidcAuthService>>()));
		builder.Services.AddTransient<AuthorizationMessageHandler>();

		// ── Catalog.Api / Ordering.Api — both reached via GatewayService.Api's YARP routes ──
		builder.Services.AddHttpClient<ICatalogApiClient, CatalogApiClient>(client =>
		{
			client.BaseAddress = new Uri(AppSettings.GatewayBaseUrl);
		}).AddHttpMessageHandler<AuthorizationMessageHandler>();

		builder.Services.AddHttpClient<IOrderingApiClient, OrderingApiClient>(client =>
		{
			client.BaseAddress = new Uri(AppSettings.GatewayBaseUrl);
		}).AddHttpMessageHandler<AuthorizationMessageHandler>();

		// ── Basket.Api — gRPC-only, wires its own channel + call credentials ──
		builder.Services.AddSingleton<IBasketApiClient, BasketApiClient>();

		// ── Pages ────────────────────────────────────────────────────────────
		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<CatalogPage>();
		builder.Services.AddTransient<BasketPage>();
		builder.Services.AddTransient<OrdersPage>();
		builder.Services.AddTransient<ProductDetailPage>();
		builder.Services.AddTransient<CheckoutPage>();
		builder.Services.AddTransient<PaymentPage>();
		builder.Services.AddTransient<OrderDetailPage>();
		builder.Services.AddSingleton<AppShell>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}

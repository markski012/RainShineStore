using RainShineStoreMobile.Pages;

namespace RainShineStoreMobile;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		// Detail/flow pages are pushed on top of the TabBar rather than being tabs
		// themselves, so they're registered as navigable routes instead of ShellContent.
		Routing.RegisterRoute(nameof(ProductDetailPage), typeof(ProductDetailPage));
		Routing.RegisterRoute(nameof(CheckoutPage), typeof(CheckoutPage));
		Routing.RegisterRoute(nameof(PaymentPage), typeof(PaymentPage));
		Routing.RegisterRoute(nameof(OrderDetailPage), typeof(OrderDetailPage));
	}
}

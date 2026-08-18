using RainShineStoreMobile.Services.Ordering;
using System.Web;

namespace RainShineStoreMobile.Pages;

[QueryProperty(nameof(OrderId), "orderId")]
public partial class PaymentPage : ContentPage
{
	private readonly IOrderingApiClient _orderingApiClient;

	// The scheme+host the confirm-payment page navigates the WebView to once Stripe
	// resolves the PaymentIntent, so the native code can intercept the navigation
	// (WebView.Navigating) instead of Stripe needing a real, internet-reachable
	// return_url - there is none for a mobile app.
	private const string ResultUrlPrefix = "https://rainshinestore.mobile.local/payment-result";

	public string OrderId { get; set; } = string.Empty;

	public PaymentPage(IOrderingApiClient orderingApiClient)
	{
		InitializeComponent();
		_orderingApiClient = orderingApiClient;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (!int.TryParse(OrderId, out var orderId))
		{
			StatusLabel.Text = "Invalid order.";
			return;
		}

		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			var intent = await _orderingApiClient.CreatePaymentIntentAsync(orderId);
			PaymentWebView.Source = new HtmlWebViewSource { Html = BuildHtml(intent.ClientSecret, intent.PublishableKey) };
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't start payment: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private static string BuildHtml(string clientSecret, string publishableKey) => $$"""
		<!DOCTYPE html>
		<html>
		<head>
		<meta name="viewport" content="width=device-width, initial-scale=1">
		<script src="https://js.stripe.com/v3/"></script>
		<style>
		  body { font-family: -apple-system, Roboto, sans-serif; padding: 12px; }
		  #submit { margin-top: 16px; width: 100%; padding: 12px; background: #635bff; color: #fff; border: none; border-radius: 6px; font-size: 16px; }
		  #submit:disabled { opacity: 0.6; }
		  #error-message { color: #df1b41; margin-top: 8px; font-size: 14px; }
		</style>
		</head>
		<body>
		  <div id="payment-element"></div>
		  <button id="submit">Pay now</button>
		  <div id="error-message"></div>
		  <script>
		    const stripe = Stripe("{{publishableKey}}");
		    const elements = stripe.elements({ clientSecret: "{{clientSecret}}" });
		    const paymentElement = elements.create("payment");
		    paymentElement.mount("#payment-element");

		    const submitButton = document.getElementById("submit");
		    const errorMessage = document.getElementById("error-message");

		    submitButton.addEventListener("click", async () => {
		      submitButton.disabled = true;
		      errorMessage.textContent = "";

		      const { error, paymentIntent } = await stripe.confirmPayment({
		        elements,
		        redirect: "if_required",
		      });

		      if (error) {
		        errorMessage.textContent = error.message || "Payment failed. Please try again.";
		        submitButton.disabled = false;
		        return;
		      }

		      // Hand control back to the native app by navigating to a well-known URL that
		      // WebView.Navigating intercepts and cancels - there's no real page there.
		      window.location.href = "{{ResultUrlPrefix}}?status=" + paymentIntent.status;
		    });
		  </script>
		</body>
		</html>
		""";

	private async void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
	{
		if (!e.Url.StartsWith(ResultUrlPrefix, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		e.Cancel = true;

		var query = HttpUtility.ParseQueryString(new Uri(e.Url).Query);
		var status = query["status"];

		if (string.Equals(status, "succeeded", StringComparison.OrdinalIgnoreCase))
		{
			Services.HapticsHelper.TryClick();
			await Shell.Current.GoToAsync($"{nameof(OrderDetailPage)}?orderId={OrderId}");
		}
		else
		{
			StatusLabel.Text = $"Payment status: {status}. You can try again from your order.";
		}
	}
}

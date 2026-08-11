using RainShineStoreMobile.Services.Auth;
using RainShineStoreMobile.Services.Basket;
using RainShineStoreMobile.Services.Ordering;

namespace RainShineStoreMobile.Pages;

public partial class CheckoutPage : ContentPage
{
	private readonly IBasketApiClient _basketApiClient;
	private readonly IOrderingApiClient _orderingApiClient;
	private readonly IAuthService _authService;

	private IReadOnlyList<BasketItemDto> _basketItems = [];

	public CheckoutPage(IBasketApiClient basketApiClient, IOrderingApiClient orderingApiClient, IAuthService authService)
	{
		InitializeComponent();
		_basketApiClient = basketApiClient;
		_orderingApiClient = orderingApiClient;
		_authService = authService;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		StatusLabel.Text = string.Empty;
		try
		{
			_basketItems = await _basketApiClient.GetBasketAsync();
			var total = _basketItems.Sum(i => i.UnitPrice * i.Quantity);
			SummaryLabel.Text = _basketItems.Count == 0
				? "Your basket is empty."
				: $"{_basketItems.Count} item(s) - Total {total:C}";
			PlaceOrderButton.IsEnabled = _basketItems.Count > 0;
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load your basket: {ex.Message}";
			PlaceOrderButton.IsEnabled = false;
		}
	}

	private async void OnPlaceOrderClicked(object? sender, EventArgs e)
	{
		if (_basketItems.Count == 0) return;

		if (string.IsNullOrWhiteSpace(StreetEntry.Text) || string.IsNullOrWhiteSpace(CityEntry.Text) ||
			string.IsNullOrWhiteSpace(StateEntry.Text) || string.IsNullOrWhiteSpace(ZipEntry.Text) ||
			string.IsNullOrWhiteSpace(CountryEntry.Text))
		{
			StatusLabel.Text = "Please fill in all shipping fields.";
			return;
		}

		PlaceOrderButton.IsEnabled = false;
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			var accessToken = await _authService.GetAccessTokenAsync()
				?? throw new InvalidOperationException("You need to sign in again.");
			var claims = JwtPayloadReader.ReadClaims(accessToken);
			var userId = claims.GetString("sub") ?? throw new InvalidOperationException("Missing user identity in access token.");
			var userName = claims.GetString("name") ?? claims.GetString("preferred_username") ?? userId;

			var cardTypes = await _orderingApiClient.GetCardTypesAsync();
			var cardTypeId = cardTypes.FirstOrDefault()?.Id ?? 1;

			var request = new CreateOrderRequestDto
			{
				UserId = userId,
				UserName = userName,
				Street = StreetEntry.Text,
				City = CityEntry.Text,
				State = StateEntry.Text,
				Country = CountryEntry.Text,
				ZipCode = ZipEntry.Text,
				// Placeholder card fields - Ordering.Api's order-creation endpoint predates
				// the Stripe integration and still requires these, but the actual charge
				// happens afterwards via POST /api/payment/create-intent (see PaymentPage).
				CardNumber = "4242424242424242",
				CardHolderName = userName,
				CardExpiration = DateTime.UtcNow.AddYears(3),
				CardSecurityNumber = "123",
				CardTypeId = cardTypeId,
				Buyer = userName,
				Items = _basketItems.Select(i => new CreateOrderItemDto
				{
					ProductId = i.ProductId,
					ProductName = i.ProductName,
					UnitPrice = (decimal)i.UnitPrice,
					OldUnitPrice = 0,
					Quantity = i.Quantity,
					PictureUrl = i.PictureUrl,
				}).ToList(),
			};

			var orderId = await _orderingApiClient.CreateOrderAsync(request);

			// The basket is server-side state independent of the order snapshot just
			// submitted, so it must be cleared explicitly now that the order has its
			// own copy of the line items.
			await _basketApiClient.DeleteBasketAsync();

			await Shell.Current.GoToAsync($"{nameof(PaymentPage)}?orderId={orderId}");
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't place your order: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
			PlaceOrderButton.IsEnabled = true;
		}
	}
}

using RainShineStoreMobile.Services.Ordering;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace RainShineStoreMobile.Pages;

[QueryProperty(nameof(OrderId), "orderId")]
public partial class OrderDetailPage : ContentPage, INotifyPropertyChanged
{
	private readonly IOrderingApiClient _orderingApiClient;
	public ObservableCollection<OrderItemDto> Items { get; } = [];

	private bool _hasOrderData;
	public bool HasOrderData
	{
		get => _hasOrderData;
		set
		{
			if (_hasOrderData == value) return;
			_hasOrderData = value;
			OnPropertyChanged(nameof(HasOrderData));
		}
	}

	public string OrderId { get; set; } = string.Empty;

	public OrderDetailPage(IOrderingApiClient orderingApiClient)
	{
		InitializeComponent();
		_orderingApiClient = orderingApiClient;
		BindingContext = this;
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
		HasOrderData = false;
		try
		{
			var order = await _orderingApiClient.GetOrderAsync(orderId);
			if (order is null)
			{
				StatusLabel.Text = "Order not found.";
				return;
			}

			TitleLabel.Text = $"Order #{order.OrderNumber}";
			OrderStatusLabel.Text = $"Status: {order.Status}";
			TrackingLabel.Text = string.IsNullOrWhiteSpace(order.TrackingNumber)
				? "No tracking number yet"
				: $"Tracking: {order.TrackingNumber}";
			DateLabel.Text = $"Placed on {order.Date:d}";
			AddressLabel.Text = string.Join(", ", new[] { order.Street, order.City, order.State, order.Zipcode, order.Country }
				.Where(part => !string.IsNullOrWhiteSpace(part)));

			Items.Clear();
			foreach (var item in order.OrderItems)
			{
				Items.Add(item);
			}

			TotalLabel.Text = $"Total: {order.Total:C}";

			// Mirrors PaymentApi.CreatePaymentIntentAsync's own guard: it only rejects
			// once an order is Paid/Shipped/Cancelled, so any earlier status can still
			// (re)start payment.
			PayNowButton.IsVisible = order.Status is not ("Paid" or "Shipped" or "Cancelled");

			HasOrderData = true;
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load this order: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private async void OnPayNowClicked(object? sender, EventArgs e)
	{
		await Shell.Current.GoToAsync($"{nameof(PaymentPage)}?orderId={OrderId}");
	}
}

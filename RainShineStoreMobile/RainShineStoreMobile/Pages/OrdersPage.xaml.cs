using RainShineStoreMobile.Services.Ordering;
using System.Collections.ObjectModel;

namespace RainShineStoreMobile.Pages;

public partial class OrdersPage : ContentPage
{
	private readonly IOrderingApiClient _orderingApiClient;
	public ObservableCollection<OrderSummaryDto> Orders { get; } = [];

	public OrdersPage(IOrderingApiClient orderingApiClient)
	{
		InitializeComponent();
		_orderingApiClient = orderingApiClient;
		BindingContext = this;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await LoadAsync();
	}

	private async Task LoadAsync()
	{
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			var orders = await _orderingApiClient.GetMyOrdersAsync();
			Orders.Clear();
			foreach (var order in orders)
			{
				Orders.Add(order);
			}

			if (Orders.Count == 0)
			{
				StatusLabel.Text = "You have no orders yet.";
			}
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load your orders: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnPullToRefresh(object? sender, EventArgs e)
	{
		await LoadAsync();
		ItemsRefreshView.IsRefreshing = false;
	}

	private async void OnOrderSelected(object? sender, SelectionChangedEventArgs e)
	{
		if (e.CurrentSelection.FirstOrDefault() is not OrderSummaryDto order) return;
		((CollectionView)sender!).SelectedItem = null;

		await Shell.Current.GoToAsync($"{nameof(OrderDetailPage)}?orderId={order.OrderNumber}");
	}
}

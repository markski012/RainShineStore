using RainShineStoreMobile.Services.Basket;
using System.Collections.ObjectModel;

namespace RainShineStoreMobile.Pages;

public partial class BasketPage : ContentPage
{
	private readonly IBasketApiClient _basketApiClient;
	public ObservableCollection<BasketItemDto> Items { get; } = [];

	public BasketPage(IBasketApiClient basketApiClient)
	{
		InitializeComponent();
		_basketApiClient = basketApiClient;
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
			var items = await _basketApiClient.GetBasketAsync();
			Items.Clear();
			foreach (var item in items)
			{
				Items.Add(item);
			}

			if (Items.Count == 0)
			{
				StatusLabel.Text = "Your basket is empty.";
			}

			UpdateTotal();
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load your basket: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private void UpdateTotal()
	{
		var total = Items.Sum(i => i.UnitPrice * i.Quantity);
		TotalLabel.Text = $"Total: {total:C}";
		CheckoutButton.IsEnabled = Items.Count > 0;
	}

	private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnPullToRefresh(object? sender, EventArgs e)
	{
		await LoadAsync();
		ItemsRefreshView.IsRefreshing = false;
	}

	private async void OnClearClicked(object? sender, EventArgs e)
	{
		BusyIndicator.IsRunning = true;
		try
		{
			await _basketApiClient.DeleteBasketAsync();
			Items.Clear();
			StatusLabel.Text = "Your basket is empty.";
			UpdateTotal();
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't clear your basket: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private async void OnIncrementClicked(object? sender, EventArgs e) =>
		await ChangeQuantityAsync(GetItem(sender), delta: 1);

	private async void OnDecrementClicked(object? sender, EventArgs e) =>
		await ChangeQuantityAsync(GetItem(sender), delta: -1);

	private async void OnRemoveClicked(object? sender, EventArgs e)
	{
		var item = GetItem(sender);
		if (item is null) return;
		await PersistAsync(Items.Where(i => i.ProductId != item.ProductId).ToList());
	}

	private static BasketItemDto? GetItem(object? sender) =>
		(sender as BindableObject)?.BindingContext as BasketItemDto;

	private async Task ChangeQuantityAsync(BasketItemDto? item, int delta)
	{
		if (item is null) return;

		var newQuantity = item.Quantity + delta;
		if (newQuantity < 1) return;

		var updated = Items.Select(i => i.ProductId == item.ProductId ? i with { Quantity = newQuantity } : i).ToList();
		await PersistAsync(updated);
	}

	private async Task PersistAsync(IReadOnlyList<BasketItemDto> items)
	{
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			var result = await _basketApiClient.UpdateBasketAsync(items);
			Items.Clear();
			foreach (var i in result)
			{
				Items.Add(i);
			}

			if (Items.Count == 0)
			{
				StatusLabel.Text = "Your basket is empty.";
			}

			UpdateTotal();
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't update your basket: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private async void OnCheckoutClicked(object? sender, EventArgs e)
	{
		if (Items.Count == 0) return;
		await Shell.Current.GoToAsync(nameof(CheckoutPage));
	}
}

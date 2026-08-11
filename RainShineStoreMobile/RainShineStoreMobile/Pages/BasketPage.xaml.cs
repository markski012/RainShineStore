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

	private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnClearClicked(object? sender, EventArgs e)
	{
		BusyIndicator.IsRunning = true;
		try
		{
			await _basketApiClient.DeleteBasketAsync();
			Items.Clear();
			StatusLabel.Text = "Your basket is empty.";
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
}

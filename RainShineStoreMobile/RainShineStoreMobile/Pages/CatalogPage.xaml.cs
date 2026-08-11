using RainShineStoreMobile.Services.Catalog;
using System.Collections.ObjectModel;

namespace RainShineStoreMobile.Pages;

public partial class CatalogPage : ContentPage
{
	private readonly ICatalogApiClient _catalogApiClient;
	public ObservableCollection<CatalogItemDto> Items { get; } = [];

	public CatalogPage(ICatalogApiClient catalogApiClient)
	{
		InitializeComponent();
		_catalogApiClient = catalogApiClient;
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
			var items = await _catalogApiClient.GetItemsAsync();
			Items.Clear();
			foreach (var item in items)
			{
				Items.Add(item);
			}

			if (Items.Count == 0)
			{
				StatusLabel.Text = "No products found.";
			}
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load the catalog: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();
}

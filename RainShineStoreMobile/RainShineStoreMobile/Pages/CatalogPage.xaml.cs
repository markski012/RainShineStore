using RainShineStoreMobile.Services.Catalog;
using System.Collections.ObjectModel;

namespace RainShineStoreMobile.Pages;

public partial class CatalogPage : ContentPage
{
	private readonly ICatalogApiClient _catalogApiClient;
	public ObservableCollection<CatalogItemDto> Items { get; } = [];

	private const int PageSize = 20;
	private int _pageIndex;
	private long _totalCount;
	private IReadOnlyList<CatalogTypeDto> _types = [];
	private IReadOnlyList<CatalogBrandDto> _brands = [];

	// Guards SelectedIndexChanged from firing a reload while we're populating
	// the Picker.ItemsSource ourselves (e.g. on first load).
	private bool _suppressFilterEvents;

	// Adaptive grid: a single column on narrow/mobile widths, growing to a
	// multi-column grid as the window widens (desktop). ~280 logical pixels
	// per card keeps product cards readable at any column count.
	private const double CardTargetWidth = 280;
	private int _currentColumnCount = 1;

	public CatalogPage(ICatalogApiClient catalogApiClient)
	{
		InitializeComponent();
		_catalogApiClient = catalogApiClient;
		BindingContext = this;
		UpdateItemsLayout(Width);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await LoadFiltersAsync();
		await LoadAsync();
	}

	private async Task LoadFiltersAsync()
	{
		try
		{
			_types = await _catalogApiClient.GetCatalogTypesAsync();
			_brands = await _catalogApiClient.GetCatalogBrandsAsync();

			_suppressFilterEvents = true;
			TypeFilterPicker.ItemsSource = new List<string> { "All types" }.Concat(_types.Select(t => t.Type)).ToList();
			BrandFilterPicker.ItemsSource = new List<string> { "All brands" }.Concat(_brands.Select(b => b.Brand)).ToList();
			TypeFilterPicker.SelectedIndex = 0;
			BrandFilterPicker.SelectedIndex = 0;
			_suppressFilterEvents = false;
		}
		catch (Exception ex)
		{
			// Filters are a progressive enhancement over plain browsing - if they fail to
			// load, leave the pickers empty rather than blocking the whole page.
			StatusLabel.Text = $"Couldn't load filters: {ex.Message}";
		}
	}

	private int? SelectedTypeId =>
		TypeFilterPicker.SelectedIndex > 0 ? _types[TypeFilterPicker.SelectedIndex - 1].Id : null;

	private int? SelectedBrandId =>
		BrandFilterPicker.SelectedIndex > 0 ? _brands[BrandFilterPicker.SelectedIndex - 1].Id : null;

	private async Task LoadAsync()
	{
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			var typeId = SelectedTypeId;
			var page = typeId is not null
				? await _catalogApiClient.GetItemsByTypeAndBrandAsync(typeId.Value, SelectedBrandId, _pageIndex, PageSize)
				: await _catalogApiClient.GetItemsAsync(_pageIndex, PageSize);

			_totalCount = page.Count;

			Items.Clear();
			foreach (var item in page.Data)
			{
				Items.Add(item);
			}

			if (Items.Count == 0)
			{
				StatusLabel.Text = "No products found.";
			}

			UpdatePagingControls();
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

	private void UpdatePagingControls()
	{
		var totalPages = _totalCount == 0 ? 1 : (int)Math.Ceiling(_totalCount / (double)PageSize);
		PageLabel.Text = $"Page {_pageIndex + 1} of {totalPages}";
		PreviousPageButton.IsEnabled = _pageIndex > 0;
		NextPageButton.IsEnabled = (long)(_pageIndex + 1) * PageSize < _totalCount;
	}

	private async void OnRefreshClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnPullToRefresh(object? sender, EventArgs e)
	{
		await LoadAsync();
		ItemsRefreshView.IsRefreshing = false;
	}

	private async void OnFilterChanged(object? sender, EventArgs e)
	{
		if (_suppressFilterEvents) return;
		_pageIndex = 0;
		await LoadAsync();
	}

	private async void OnClearFilterClicked(object? sender, EventArgs e)
	{
		_suppressFilterEvents = true;
		TypeFilterPicker.SelectedIndex = 0;
		BrandFilterPicker.SelectedIndex = 0;
		_suppressFilterEvents = false;

		_pageIndex = 0;
		await LoadAsync();
	}

	private async void OnPreviousPageClicked(object? sender, EventArgs e)
	{
		if (_pageIndex == 0) return;
		_pageIndex--;
		await LoadAsync();
	}

	private async void OnNextPageClicked(object? sender, EventArgs e)
	{
		_pageIndex++;
		await LoadAsync();
	}

	private async void OnItemSelected(object? sender, SelectionChangedEventArgs e)
	{
		if (e.CurrentSelection.FirstOrDefault() is not CatalogItemDto item) return;

		// Deselect immediately so re-tapping the same item after returning fires SelectionChanged again.
		((CollectionView)sender!).SelectedItem = null;

		await Shell.Current.GoToAsync($"{nameof(ProductDetailPage)}?itemId={item.Id}");
	}

	private void OnPageSizeChanged(object? sender, EventArgs e) => UpdateItemsLayout(Width);

	private void UpdateItemsLayout(double width)
	{
		var columnCount = width > 0 ? Math.Max(1, (int)(width / CardTargetWidth)) : 1;
		if (columnCount == _currentColumnCount) return;

		_currentColumnCount = columnCount;
		ItemsCollectionView.ItemsLayout = columnCount > 1
			? new GridItemsLayout(columnCount, ItemsLayoutOrientation.Vertical) { VerticalItemSpacing = 4, HorizontalItemSpacing = 4 }
			: new LinearItemsLayout(ItemsLayoutOrientation.Vertical);
	}
}

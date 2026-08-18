using RainShineStoreMobile.Services.Basket;
using RainShineStoreMobile.Services.Catalog;
using System.Collections.ObjectModel;

namespace RainShineStoreMobile.Pages;

[QueryProperty(nameof(ItemId), "itemId")]
public partial class ProductDetailPage : ContentPage
{
	private readonly ICatalogApiClient _catalogApiClient;
	private readonly IBasketApiClient _basketApiClient;

	public ObservableCollection<ProductReviewDto> Reviews { get; } = [];

	private CatalogItemDto? _item;
	private int _quantity = 1;

	public string ItemId { get; set; } = string.Empty;

	public ProductDetailPage(ICatalogApiClient catalogApiClient, IBasketApiClient basketApiClient)
	{
		InitializeComponent();
		_catalogApiClient = catalogApiClient;
		_basketApiClient = basketApiClient;
		BindingContext = this;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (!int.TryParse(ItemId, out var id))
		{
			StatusLabel.Text = "Invalid product.";
			return;
		}

		await LoadAsync(id);
	}

	private async Task LoadAsync(int id)
	{
		BusyIndicator.IsRunning = true;
		StatusLabel.Text = string.Empty;
		try
		{
			_item = await _catalogApiClient.GetItemByIdAsync(id);
			if (_item is null)
			{
				StatusLabel.Text = "Product not found.";
				return;
			}

			ItemImage.Source = _item.PictureUrl;
			NameLabel.Text = _item.Name;
			DescriptionLabel.Text = _item.Description;
			PriceLabel.Text = _item.IsOnSale && _item.SalePrice is not null
				? $"{_item.SalePrice:C} (was {_item.Price:C})"
				: $"{_item.Price:C}";

			var summary = await _catalogApiClient.GetItemReviewSummaryAsync(id);
			RatingSummaryLabel.Text = summary is { TotalReviews: > 0 }
				? $"{summary.AverageRating:0.0} ★ average"
				: "No ratings yet";
			RatingCountLabel.Text = summary?.TotalReviews switch
			{
				null or 0 => "0 reviews",
				1 => "1 review",
				var n => $"{n} reviews",
			};

			var reviews = await _catalogApiClient.GetItemReviewsAsync(id);
			Reviews.Clear();
			foreach (var review in reviews.Data)
			{
				Reviews.Add(review);
			}
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Couldn't load this product: {ex.Message}";
		}
		finally
		{
			BusyIndicator.IsRunning = false;
		}
	}

	private void OnDecrementQuantityClicked(object? sender, EventArgs e)
	{
		if (_quantity <= 1) return;
		_quantity--;
		QuantityLabel.Text = _quantity.ToString();
	}

	private void OnIncrementQuantityClicked(object? sender, EventArgs e)
	{
		_quantity++;
		QuantityLabel.Text = _quantity.ToString();
	}

	private async void OnAddToBasketClicked(object? sender, EventArgs e)
	{
		if (_item is null) return;

		AddToBasketButton.IsEnabled = false;
		AddToBasketStatusLabel.TextColor = Colors.Green;
		AddToBasketStatusLabel.Text = string.Empty;
		try
		{
			// Basket.Api's gRPC contract is a full-snapshot update (no incremental
			// add-line RPC), so merge into the existing basket client-side.
			var current = (await _basketApiClient.GetBasketAsync()).ToList();
			var existingIndex = current.FindIndex(i => i.ProductId == _item.Id);
			var unitPrice = _item.IsOnSale && _item.SalePrice is not null ? (double)_item.SalePrice.Value : (double)_item.Price;

			if (existingIndex >= 0)
			{
				var existing = current[existingIndex];
				current[existingIndex] = existing with { Quantity = existing.Quantity + _quantity };
			}
			else
			{
				current.Add(new BasketItemDto(_item.Id, _item.Name, _quantity, unitPrice, _item.PictureUrl));
			}

			await _basketApiClient.UpdateBasketAsync(current);
			AddToBasketStatusLabel.Text = $"Added {_quantity} to your basket.";
			Services.HapticsHelper.TryClick();
		}
		catch (Exception ex)
		{
			AddToBasketStatusLabel.TextColor = Colors.Red;
			AddToBasketStatusLabel.Text = $"Couldn't add to basket: {ex.Message}";
		}
		finally
		{
			AddToBasketButton.IsEnabled = true;
		}
	}

	private async void OnSubmitReviewClicked(object? sender, EventArgs e)
	{
		if (_item is null) return;

		if (string.IsNullOrWhiteSpace(ReviewerNameEntry.Text) ||
			string.IsNullOrWhiteSpace(ReviewTitleEntry.Text) ||
			string.IsNullOrWhiteSpace(ReviewBodyEditor.Text) ||
			ReviewRatingPicker.SelectedItem is not string ratingText)
		{
			ReviewStatusLabel.TextColor = Colors.Red;
			ReviewStatusLabel.Text = "Please fill in your name, title, review and rating.";
			return;
		}

		SubmitReviewButton.IsEnabled = false;
		ReviewStatusLabel.TextColor = Colors.Gray;
		ReviewStatusLabel.Text = "Submitting...";
		try
		{
			var request = new SubmitReviewRequestDto
			{
				ReviewerName = ReviewerNameEntry.Text,
				Title = ReviewTitleEntry.Text,
				Body = ReviewBodyEditor.Text,
				Rating = int.Parse(ratingText),
			};

			var created = await _catalogApiClient.SubmitItemReviewAsync(_item.Id, request);
			Reviews.Insert(0, created);

			ReviewerNameEntry.Text = string.Empty;
			ReviewTitleEntry.Text = string.Empty;
			ReviewBodyEditor.Text = string.Empty;
			ReviewRatingPicker.SelectedItem = null;

			ReviewStatusLabel.TextColor = Colors.Green;
			ReviewStatusLabel.Text = "Thanks for your review!";
		}
		catch (Exception ex)
		{
			ReviewStatusLabel.TextColor = Colors.Red;
			ReviewStatusLabel.Text = $"Couldn't submit your review: {ex.Message}";
		}
		finally
		{
			SubmitReviewButton.IsEnabled = true;
		}
	}
}

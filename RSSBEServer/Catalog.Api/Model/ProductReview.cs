namespace RainShineStore.Catalog.Api.Model
{
    public class ProductReview
    {
        public int Id { get; set; }
        public int CatalogItemId { get; set; }
        public CatalogItem CatalogItem { get; set; } = null!;
        public string ReviewerName { get; set; } = string.Empty;
        public string? ReviewerEmail { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;

        /// <summary>Rating from 1 (lowest) to 5 (highest).</summary>
        public int Rating { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

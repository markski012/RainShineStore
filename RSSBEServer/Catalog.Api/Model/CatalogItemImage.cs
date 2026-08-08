namespace RainShineStore.Catalog.Api.Model
{
    public class CatalogItemImage
    {
        public int Id { get; set; }

        public int CatalogItemId { get; set; }
        public CatalogItem CatalogItem { get; set; } = null!;

        /// <summary>File name stored in S3 / object storage.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Public URL (relative or absolute) to serve the image.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>True for the hero/primary image shown in listings.</summary>
        public bool IsMain { get; set; }

        /// <summary>Zero-based position in the gallery slider.</summary>
        public int DisplayOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

}

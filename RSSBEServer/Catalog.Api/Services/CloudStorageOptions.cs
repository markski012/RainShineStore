namespace RainShineStore.Catalog.Api.Services
{
    public class CloudStorageOptions
    {
        /// <summary>Private S3-compatible service endpoint. Leave empty to disable catalog image storage.</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>Browser-facing Catalog API base URL used to serve stored images.</summary>
        public string PublicBaseUrl { get; set; } = string.Empty;

        /// <summary>Bucket name (default: rainshine-products)</summary>
        public string BucketName { get; set; } = "rainshine-products";

        /// <summary>S3 / MinIO access key. When set, the S3-authenticated service is used instead of plain HTTP.</summary>
        public string AccessKey { get; set; } = string.Empty;

        /// <summary>S3 / MinIO secret key.</summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>Use path-style URLs (required for MinIO). Default: true.</summary>
        public bool ForcePathStyle { get; set; } = true;

        /// <summary>S3 region. MinIO ignores this but the SDK requires it for SigV4 signing. Default: us-east-1.</summary>
        public string Region { get; set; } = "us-east-1";

        /// <summary>Returns true when S3 credentials are present.</summary>
        public bool IsS3Configured =>
            !string.IsNullOrWhiteSpace(BaseUrl) &&
            !string.IsNullOrWhiteSpace(AccessKey) &&
            !string.IsNullOrWhiteSpace(SecretKey);

        public string GetPublicUrl(string fileName) =>
            string.IsNullOrEmpty(fileName) || string.IsNullOrWhiteSpace(PublicBaseUrl)
                ? string.Empty
                : $"{PublicBaseUrl.TrimEnd('/')}/api/catalog/items/pics/{Uri.EscapeDataString(fileName)}?api-version=1";
    }
}

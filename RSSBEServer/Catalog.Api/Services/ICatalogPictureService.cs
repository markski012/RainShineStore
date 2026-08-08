namespace RainShineStore.Catalog.Api.Services
{
    /// <summary>
    /// Service interface for managing catalog item pictures
    /// </summary>
    public interface ICatalogPictureService
    {
        Task<string> UploadPictureAsync(Stream content, string fileName, string contentType);
        Task<(Stream Stream, string ContentType, DateTimeOffset LastModified)> GetPictureAsync(string fileName);
        Task<bool> DeletePictureAsync(string fileName);
        Task<bool> ExistsAsync(string fileName);

        /// <summary>
        /// Returns a direct public URL to the picture in MinIO/S3 storage.
        /// Requires the bucket to have public-read policy applied.
        /// </summary>
        string GetPublicUrl(string fileName);
    }
}

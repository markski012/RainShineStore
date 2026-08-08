using Microsoft.Extensions.Options;

namespace RainShineStore.Catalog.Api.Services
{
    /// <summary>
    /// ICatalogPictureService backed by the RSMITSCloud custom HTTP storage service.
    /// Replaces the previous S3/MinIO implementation; no AWS SDK dependency required.
    /// </summary>
    public class HttpStoragePictureService : ICatalogPictureService
    {
        private readonly HttpClient _http;
        private readonly string _bucket;
        private readonly string _baseUrl;
        private readonly CloudStorageOptions _options;
        private readonly bool _isConfigured;
        private readonly ILogger<HttpStoragePictureService> _logger;

        public HttpStoragePictureService(
            HttpClient http,
            IOptions<CloudStorageOptions> options,
            ILogger<HttpStoragePictureService> logger)
        {
            _http = http;
            _options = options.Value;
            _bucket = _options.BucketName;
            _baseUrl = _options.BaseUrl?.TrimEnd('/') ?? string.Empty;
            _isConfigured = !string.IsNullOrWhiteSpace(_baseUrl);
            _logger = logger;

            _logger.LogInformation(
                "HttpStoragePictureService — BaseUrl: {BaseUrl}, Bucket: {Bucket}",
                _baseUrl, _bucket);
        }

        public string GetPublicUrl(string fileName) => _options.GetPublicUrl(fileName);

        public async Task<string> UploadPictureAsync(Stream content, string fileName, string contentType)
        {
            EnsureConfigured();
            var url = $"{_baseUrl}/{_bucket}/{Uri.EscapeDataString(fileName)}";
            using var sc = new StreamContent(content);
            sc.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

            var response = await _http.PutAsync(url, sc);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Uploaded {FileName} to bucket {Bucket}", fileName, _bucket);
            return fileName;
        }

        public async Task<(Stream Stream, string ContentType, DateTimeOffset LastModified)> GetPictureAsync(string fileName)
        {
            EnsureConfigured();
            var url = $"{_baseUrl}/{_bucket}/{Uri.EscapeDataString(fileName)}";
            var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var lastModified = response.Content.Headers.LastModified ?? DateTimeOffset.UtcNow;

            return (await response.Content.ReadAsStreamAsync(), contentType, lastModified);
        }

        public async Task<bool> DeletePictureAsync(string fileName)
        {
            if (!_isConfigured)
                return false;

            var url = $"{_baseUrl}/{_bucket}/{Uri.EscapeDataString(fileName)}";
            var response = await _http.DeleteAsync(url);

            if (response.IsSuccessStatusCode) return true;
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return false;

            _logger.LogWarning("Delete {FileName} returned {Status}", fileName, (int)response.StatusCode);
            return false;
        }

        public async Task<bool> ExistsAsync(string fileName)
        {
            if (!_isConfigured)
                return false;

            var url = $"{_baseUrl}/{_bucket}/{Uri.EscapeDataString(fileName)}";
            try
            {
                var response = await _http.SendAsync(
                    new HttpRequestMessage(HttpMethod.Head, url));

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not check existence of {FileName}", fileName);
                return false;
            }
        }

        private void EnsureConfigured()
        {
            if (_isConfigured)
                return;

            throw new InvalidOperationException(
                "CloudStorage:BaseUrl is not configured. Configure a reachable HTTP storage service before using catalog image storage.");
        }
    }
}

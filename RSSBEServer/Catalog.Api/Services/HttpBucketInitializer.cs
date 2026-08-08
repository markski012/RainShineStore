using Microsoft.Extensions.Options;

namespace RainShineStore.Catalog.Api.Services
{
    /// <summary>
    /// Ensures the storage bucket exists in the RSMITSCloud service on startup.
    /// Replaces the previous S3BucketInitializer.
    /// </summary>
    public class HttpBucketInitializer(
        IHttpClientFactory httpClientFactory,
        IOptions<CloudStorageOptions> options,
        ILogger<HttpBucketInitializer> logger) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var baseUrl = options.Value.BaseUrl?.TrimEnd('/');
            var bucket = options.Value.BucketName;

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                logger.LogWarning("CloudStorage:BaseUrl is not configured — skipping bucket initialisation.");
                return;
            }

            try
            {
                using var http = httpClientFactory.CreateClient("bucket-init");
                var response = await http.PostAsync(
                    $"{baseUrl}/buckets/{bucket}", null, cancellationToken);

                if (response.IsSuccessStatusCode)
                    logger.LogInformation("Storage bucket '{Bucket}' ready at {BaseUrl}", bucket, baseUrl);
                else
                    logger.LogWarning("Bucket init returned {Status} for '{Bucket}' at {BaseUrl}",
                        (int)response.StatusCode, bucket, baseUrl);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not initialise storage bucket '{Bucket}' — service may not be ready yet", bucket);
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

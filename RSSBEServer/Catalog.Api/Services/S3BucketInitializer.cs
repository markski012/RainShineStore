using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace RainShineStore.Catalog.Api.Services
{
    /// <summary>
    /// Ensures the S3/MinIO bucket exists on startup using authenticated S3 API.
    /// </summary>
    public class S3BucketInitializer(
        IAmazonS3 s3,
        IOptions<CloudStorageOptions> options,
        ILogger<S3BucketInitializer> logger) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var bucket = options.Value.BucketName;
            var baseUrl = options.Value.BaseUrl;

            try
            {
                await s3.PutBucketAsync(new PutBucketRequest
                {
                    BucketName = bucket,
                    UseClientRegion = true
                }, cancellationToken);

                logger.LogInformation("S3 bucket '{Bucket}' ready at {BaseUrl}", bucket, baseUrl);
            }
            catch (AmazonS3Exception ex) when
                (ex.ErrorCode is "BucketAlreadyExists" or "BucketAlreadyOwnedByYou")
            {
                logger.LogInformation("S3 bucket '{Bucket}' already exists at {BaseUrl}", bucket, baseUrl);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not initialise S3 bucket '{Bucket}' — bucket may need to be created manually", bucket);
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

namespace RainShineStore.Catalog.Api.Services
{
    /// <summary>
    /// ICatalogPictureService backed by an S3-compatible object store (MinIO).
    /// Uses AWS Signature V4 authentication for all operations.
    /// </summary>
    public class S3PictureService(
        IAmazonS3 s3,
        IOptions<CloudStorageOptions> options,
        ILogger<S3PictureService> logger) : ICatalogPictureService
    {
        private readonly string _bucket = options.Value.BucketName;
        private readonly CloudStorageOptions _options = options.Value;

        public string GetPublicUrl(string fileName) => _options.GetPublicUrl(fileName);

        public async Task<string> UploadPictureAsync(Stream content, string fileName, string contentType)
        {
            var request = new PutObjectRequest
            {
                BucketName = _bucket,
                Key = fileName,
                InputStream = content,
                ContentType = contentType,
            };

            await s3.PutObjectAsync(request);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Uploaded {FileName} to bucket {Bucket}", fileName, _bucket);
            }
            return fileName;
        }

        public async Task<(Stream Stream, string ContentType, DateTimeOffset LastModified)> GetPictureAsync(string fileName)
        {
            var response = await s3.GetObjectAsync(_bucket, fileName);

            var contentType = response.Headers.ContentType ?? "application/octet-stream";
            var lastModified = response.LastModified.HasValue
                ? new DateTimeOffset(response.LastModified.Value, TimeSpan.Zero)
                : DateTimeOffset.UtcNow;

            return (response.ResponseStream, contentType, lastModified);
        }

        public async Task<bool> DeletePictureAsync(string fileName)
        {
            try
            {
                await s3.DeleteObjectAsync(_bucket, fileName);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return false;
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(ex, "Failed to delete {FileName} from bucket {Bucket}", fileName, _bucket);
                }
                return false;
            }
        }

        public async Task<bool> ExistsAsync(string fileName)
        {
            try
            {
                await s3.GetObjectMetadataAsync(_bucket, fileName);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return false;
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(ex, "Could not check existence of {FileName} in bucket {Bucket}", fileName, _bucket);
                }
                return false;
            }
        }
    }
}

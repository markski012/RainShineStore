using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RainShineStore.Catalog.Api.Apis;
using RainShineStore.Catalog.Api.Model;
using RainShineStore.Catalog.Api.Services;
using System.Text.Json;

namespace RainShineStore.Catalog.Api.Infrastructure;

public partial class CatalogContextSeed(
    IWebHostEnvironment env,
    IOptions<CatalogOptions> settings,
    IOptions<CloudStorageOptions> cloudStorageOptions,
    ICatalogAI catalogAI,
    ICatalogPictureService pictureService,
    ILogger<CatalogContextSeed> logger) : IDbSeeder<CatalogContext>
{
    // Curated outdoor/sports Unsplash photos used when no real image exists in S3.
    // Assigned deterministically by item.Id so each product always gets the same photo.

    public async Task SeedAsync(CatalogContext context)
    {
        var hasCloudStorage = !string.IsNullOrWhiteSpace(cloudStorageOptions.Value.BaseUrl);
        var useCustomizationData = settings.Value.UseCustomizationData;
        var contentRootPath = env.ContentRootPath;
        var picturePath = env.WebRootPath;

        if (hasCloudStorage)
        {
            // Normalize stored picture data so downstream services can rely on the public storage URL in the database.
            var existingItems = await context.CatalogItems.ToListAsync();
            var itemsNeedingPictureData = existingItems
                .Where(NeedsPictureDataUpdate)
                .ToList();

            if (itemsNeedingPictureData.Any())
            {
                foreach (var item in itemsNeedingPictureData)
                {
                    item.PictureFileName = GetPictureFileName(item);
                    item.PictureUrl = pictureService.GetPublicUrl(item.PictureFileName);
                }

                await context.SaveChangesAsync();
                logger.LogInformation("Updated {Count} catalog items with canonical PictureFileName and PictureUrl", itemsNeedingPictureData.Count);
            }
        }

        if (!context.CatalogItems.Any())
        {
            var sourcePath = Path.Combine(contentRootPath, "Setup", "catalog.json");
            var sourceJson = File.ReadAllText(sourcePath);
            var sourceItems = JsonSerializer.Deserialize<CatalogSourceEntry[]>(sourceJson);

            context.CatalogBrands.RemoveRange(context.CatalogBrands);
            await context.CatalogBrands.AddRangeAsync(sourceItems.Select(x => x.Brand).Distinct()
                .Select(brandName => new CatalogBrand { Brand = brandName }));
            logger.LogInformation("Seeded catalog with {NumBrands} brands", context.CatalogBrands.Count());

            context.CatalogTypes.RemoveRange(context.CatalogTypes);
            await context.CatalogTypes.AddRangeAsync(sourceItems.Select(x => x.Type).Distinct()
                .Select(typeName => new CatalogType { Type = typeName }));
            logger.LogInformation("Seeded catalog with {NumTypes} types", context.CatalogTypes.Count());

            await context.SaveChangesAsync();

            var brandIdsByName = await context.CatalogBrands.ToDictionaryAsync(x => x.Brand, x => x.Id);
            var typeIdsByName = await context.CatalogTypes.ToDictionaryAsync(x => x.Type, x => x.Id);

            var catalogItems = sourceItems.Select(source =>
            {
                var pictureFileName = $"{source.Id}.webp";
                return new CatalogItem
                {
                    Id = source.Id,
                    Name = source.Name,
                    Description = source.Description,
                    Price = source.Price,
                    CatalogBrandId = brandIdsByName[source.Brand],
                    CatalogTypeId = typeIdsByName[source.Type],
                    AvailableStock = 100,
                    MaxStockThreshold = 200,
                    RestockThreshold = 10,
                    PictureFileName = pictureFileName,
                    PictureUrl = hasCloudStorage ? pictureService.GetPublicUrl(pictureFileName) : string.Empty
                };
            }).ToArray();

            if (catalogAI.IsEnabled)
            {
                //logger.LogInformation("Generating {NumItems} embeddings", catalogItems.Length);
                //IReadOnlyList<Vector> embeddings = await catalogAI.GetEmbeddingsAsync(catalogItems);
                //for (int i = 0; i < catalogItems.Length; i++)
                //{
                //    catalogItems[i].Embedding = embeddings[i];
                //}
            }

            await context.CatalogItems.AddRangeAsync(catalogItems);
            logger.LogInformation("Seeded catalog with {NumItems} items", context.CatalogItems.Count());
            await SaveCatalogItemsAsync(context);

            // Assign DateAdded, SalePrice, IsOnSale, OrderCount to seeded items
            var allItems = await context.CatalogItems.ToListAsync();
            if (allItems.Any())
            {
                var rng = new Random(42); // deterministic seed
                var now = DateTime.UtcNow;
                foreach (var (item, index) in allItems.Select((x, i) => (x, i)))
                {
                    // Spread DateAdded over the past 6 months
                    item.DateAdded = now.AddDays(-rng.Next(0, 180));
                    // 30% of items are on sale
                    if (index % 3 == 0)
                    {
                        item.IsOnSale = true;
                        item.SalePrice = Math.Round(item.Price * (decimal)(0.6 + rng.NextDouble() * 0.3), 2);
                    }
                    // Order count: some bestsellers have high counts
                    item.OrderCount = rng.Next(0, 500);
                }
                await context.SaveChangesAsync();
                logger.LogInformation("Set DateAdded, SalePrice, IsOnSale, OrderCount for {Count} catalog items", allItems.Count);
            }
        }

        // Update existing items that have default DateAdded (DateTime.MinValue or very close to epoch)
        var cutoff = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var itemsNeedingDateAdded = await context.CatalogItems
            .Where(x => x.DateAdded < cutoff)
            .ToListAsync();

        if (itemsNeedingDateAdded.Any())
        {
            var rng = new Random(42);
            var now = DateTime.UtcNow;
            foreach (var (item, index) in itemsNeedingDateAdded.Select((x, i) => (x, i)))
            {
                item.DateAdded = now.AddDays(-rng.Next(0, 180));
                if (index % 3 == 0 && !item.IsOnSale)
                {
                    item.IsOnSale = true;
                    item.SalePrice = Math.Round(item.Price * (decimal)(0.6 + rng.NextDouble() * 0.3), 2);
                }
                if (item.OrderCount == 0)
                    item.OrderCount = rng.Next(0, 500);
            }
            await context.SaveChangesAsync();
            logger.LogInformation("Updated {Count} catalog items with section data", itemsNeedingDateAdded.Count);
        }

        // Ensure every catalog item has an image uploaded to cloud storage.
        // This runs on every startup but skips items whose file already exists.
        await SeedItemImagesAsync(context);
    }

    private async Task SeedItemImagesAsync(CatalogContext context)
    {
        var hasCloudStorage = !string.IsNullOrWhiteSpace(cloudStorageOptions.Value.BaseUrl);
        var allItems = await context.CatalogItems.Select(x => new { x.Id, x.PictureFileName }).ToListAsync();
        if (!allItems.Any()) return;

        // Skip if cloud storage is not configured — avoids blocking startup with connection timeouts
        if (!hasCloudStorage)
        {
            logger.LogWarning(
                "CloudStorage:BaseUrl is not configured — skipping startup image seeding. " +
                "Configure CloudStorage:BaseUrl to enable this.");
            return;
        }

        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromSeconds(15);
        // Set a browser-like User-Agent so Unsplash doesn't block us
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; CatalogSeeder/1.0)");

    }

    private bool NeedsPictureDataUpdate(CatalogItem item)
    {
        var fileName = GetPictureFileName(item);
        var expectedPictureUrl = pictureService.GetPublicUrl(fileName);

        return string.IsNullOrWhiteSpace(item.PictureFileName)
            || !string.Equals(item.PictureFileName, fileName, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(item.PictureUrl)
            || !string.Equals(item.PictureUrl, expectedPictureUrl, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetPictureFileName(CatalogItem item) =>
        string.IsNullOrWhiteSpace(item.PictureFileName) ? $"{item.Id}.webp" : item.PictureFileName;

    private static async Task SaveCatalogItemsAsync(CatalogContext context)
    {
        if (!context.Database.IsSqlServer())
        {
            await context.SaveChangesAsync();
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        var identityInsertEnabled = false;

        try
        {
            await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.Catalog ON");
            identityInsertEnabled = true;

            await context.SaveChangesAsync();

            await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.Catalog OFF");
            identityInsertEnabled = false;

            await transaction.CommitAsync();
        }
        finally
        {
            if (identityInsertEnabled)
            {
                await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.Catalog OFF");
            }
        }
    }

    private class CatalogSourceEntry
    {
        public int Id { get; set; }
        public string Type { get; set; }
        public string Brand { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
    }
}

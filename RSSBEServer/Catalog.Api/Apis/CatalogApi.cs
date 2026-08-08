using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Catalog.Api.Infrastructure;
using RainShineStore.Catalog.Api.IntegrationEvents.Events;
using RainShineStore.Catalog.Api.Model;
using RainShineStore.Catalog.Api.Services;

namespace RainShineStore.Catalog.Api.Apis;

public static partial class CatalogApi
{
    public static IEndpointRouteBuilder MapCatalogApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/catalog").HasApiVersion(1.0);

        // Routes for querying catalog items.
        api.MapGet("/items", GetAllItems);
        api.MapGet("/items/by", GetItemsByIds);
        api.MapGet("/items/{id:int}", GetItemById);
        api.MapGet("/items/by/{name:minlength(1)}", GetItemsByName);
        api.MapGet("/items/{catalogItemId:int}/pic", GetItemPictureById);
        api.MapGet("/items/pics/{filename}", GetItemPictureByFileName);

        // Routes for resolving catalog items using AI.
        api.MapGet("/items/withsemanticrelevance/{text:minlength(1)}", GetItemsBySemanticRelevance);

        // Routes for resolving catalog items by type and brand.
        api.MapGet("/items/type/{typeId}/brand/{brandId?}", GetItemsByBrandAndTypeId);
        api.MapGet("/items/type/all/brand/{brandId:int?}", GetItemsByBrandId);

        // Routes for homepage sections.
        api.MapGet("/items/new-arrivals", GetNewArrivals);
        api.MapGet("/items/best-sellers", GetBestSellers);
        api.MapGet("/items/deals", GetDeals);

        api.MapGet("/catalogtypes", async (CatalogContext context) => await context.CatalogTypes.AsNoTracking().OrderBy(x => x.Type).ToListAsync());
        api.MapGet("/catalogbrands", async (CatalogContext context) => await context.CatalogBrands.AsNoTracking().OrderBy(x => x.Brand).ToListAsync());
        api.MapPost("/catalogtypes", async (CreateCatalogTypeRequest req, CatalogContext context) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name)) return Results.BadRequest("Name is required.");
            var t = new CatalogType { Type = req.Name.Trim() };
            context.CatalogTypes.Add(t);
            await context.SaveChangesAsync();
            return Results.Created($"/api/catalog/catalogtypes/{t.Id}", new { t.Id, Name = t.Type });
        });
        api.MapPost("/catalogbrands", async (CreateCatalogBrandRequest req, CatalogContext context) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name)) return Results.BadRequest("Name is required.");
            var b = new CatalogBrand { Brand = req.Name.Trim() };
            context.CatalogBrands.Add(b);
            await context.SaveChangesAsync();
            return Results.Created($"/api/catalog/catalogbrands/{b.Id}", new { b.Id, Name = b.Brand });
        });

        // Routes for modifying catalog items.
        api.MapPut("/items", UpdateItem);
        api.MapPost("/items", CreateItem);
        api.MapDelete("/items/{id:int}", DeleteItemById);
        api.MapPost("/items/pics/upload", UploadItemPicture).DisableAntiforgery();

        // Routes for product images (gallery).
        api.MapGet("/items/{id:int}/images", GetItemImages);
        api.MapPost("/items/{id:int}/images/upload", UploadItemGalleryImage).DisableAntiforgery();
        api.MapPut("/items/{id:int}/images/{imageId:int}/main", SetMainImage);
        api.MapPut("/items/{id:int}/images/reorder", ReorderImages);
        api.MapDelete("/items/{id:int}/images/{imageId:int}", DeleteItemImage);

        // Routes for product reviews.
        api.MapGet("/items/{id:int}/reviews", GetItemReviews);
        api.MapGet("/items/{id:int}/reviews/summary", GetItemReviewSummary);
        api.MapPost("/items/{id:int}/reviews", SubmitItemReview);
        api.MapDelete("/items/{id:int}/reviews/{reviewId:int}", DeleteItemReview);

        // Bulk sync endpoint for downstream services (e.g. SearchService).
        api.MapGet("/sync/snapshot", GetSyncSnapshot);

        return app;
    }

    /// <summary>
    /// Returns a full snapshot of all catalog items for bulk-sync by downstream services
    /// (e.g. SearchService). Streaming projection; no navigation properties loaded.
    /// </summary>
    public static async Task<Ok<CatalogSyncSnapshot>> GetSyncSnapshot(
        [AsParameters] CatalogServices services)
    {
        var now = DateTime.UtcNow;

        var items = await services.Context.CatalogItems
            .AsNoTracking()
            .OrderBy(i => i.Id)
            .Select(i => new CatalogSyncItem
            {
                Id = i.Id,
                Name = i.Name,
                Description = i.Description,
                Price = i.Price,
                SalePrice = i.SalePrice ?? 0m,
                IsOnSale = i.IsOnSale,
                PictureFileName = i.PictureFileName,
                PictureUrl = i.PictureUrl,
                CatalogTypeId = i.CatalogTypeId,
                CatalogBrandId = i.CatalogBrandId,
                AvailableStock = i.AvailableStock,
                RestockThreshold = i.RestockThreshold,
                MaxStockThreshold = i.MaxStockThreshold,
                DateAdded = i.DateAdded,
                OrderCount = i.OrderCount,
            })
            .ToListAsync();

        // Resolve public picture URLs after the DB query to avoid EF translation issues.
        foreach (var item in items)
        {
            if (string.IsNullOrEmpty(item.PictureUrl) && !string.IsNullOrEmpty(item.PictureFileName))
                item.PictureUrl = services.PictureService.GetPublicUrl(item.PictureFileName);
        }

        return TypedResults.Ok(new CatalogSyncSnapshot
        {
            GeneratedAt = now,
            TotalCount = items.Count,
            Items = items,
        });
    }

    /// <summary>
    /// Resolves the public-accessible picture URL for an item.
    /// If the stored URL is already absolute (e.g. S3 uploaded via admin), use it as-is.
    /// Otherwise build a direct MinIO public URL from the PictureFileName.
    /// </summary>
    private static void ResolvePictureUrl(CatalogItem item, ICatalogPictureService pictureService)
    {
        if (!string.IsNullOrEmpty(item.PictureUrl) &&
            (item.PictureUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
             item.PictureUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            return; // already an absolute S3 URL — keep it

        if (!string.IsNullOrEmpty(item.PictureFileName))
            item.PictureUrl = pictureService.GetPublicUrl(item.PictureFileName);
    }

    private static void NormalizeStoredPictureUrl(CatalogItem item, ICatalogPictureService pictureService)
    {
        if (!string.IsNullOrWhiteSpace(item.PictureFileName))
        {
            item.PictureUrl = pictureService.GetPublicUrl(item.PictureFileName);
        }
    }

    private static string ResolveStoredImageUrl(CatalogItemImage image, ICatalogPictureService pictureService)
    {
        if (!string.IsNullOrWhiteSpace(image.Url) &&
            (image.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
             image.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            return image.Url;
        }

        return pictureService.GetPublicUrl(image.FileName);
    }

    public static async Task<Results<Ok<PaginatedItems<CatalogItem>>, BadRequest<string>>> GetAllItems(
        [AsParameters] PaginationRequest paginationRequest,
        [AsParameters] CatalogServices services)
    {
        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        var totalItems = await services.Context.CatalogItems
            .AsNoTracking()
            .LongCountAsync();

        var itemsOnPage = await services.Context.CatalogItems
            .AsNoTracking()
            .Include(c => c.CatalogBrand)
            .OrderBy(c => c.Name)
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToListAsync();

        foreach (var item in itemsOnPage)
            ResolvePictureUrl(item, services.PictureService);

        return TypedResults.Ok(new PaginatedItems<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage));
    }

    public static async Task<Ok<List<CatalogItem>>> GetItemsByIds(
        [AsParameters] CatalogServices services,
        int[] ids)
    {
        var items = await services.Context.CatalogItems
            .AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .ToListAsync();
        foreach (var item in items)
            ResolvePictureUrl(item, services.PictureService);
        return TypedResults.Ok(items);
    }

    public static async Task<Results<Ok<CatalogItem>, NotFound, BadRequest<string>>> GetItemById(
        [AsParameters] CatalogServices services,
        int id)
    {
        if (id <= 0)
        {
            return TypedResults.BadRequest("Id is not valid.");
        }

        var item = await services.Context.CatalogItems
            .AsNoTracking()
            .Include(ci => ci.CatalogBrand)
            .Include(ci => ci.CatalogType)
            .Include(ci => ci.Images.OrderBy(img => img.DisplayOrder))
            .SingleOrDefaultAsync(ci => ci.Id == id);

        if (item == null)
        {
            return TypedResults.NotFound();
        }

        ResolvePictureUrl(item, services.PictureService);
        return TypedResults.Ok(item);
    }

    public static async Task<Ok<PaginatedItems<CatalogItem>>> GetItemsByName(
        [AsParameters] PaginationRequest paginationRequest,
        [AsParameters] CatalogServices services,
        string name)
    {
        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        var query = services.Context.CatalogItems
            .AsNoTracking()
            .Where(c => c.Name.StartsWith(name));

        var totalItems = await query.LongCountAsync();

        var itemsOnPage = await query
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToListAsync();

        foreach (var item in itemsOnPage)
            ResolvePictureUrl(item, services.PictureService);

        return TypedResults.Ok(new PaginatedItems<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage));
    }

    public static async Task<IResult> GetItemPictureByFileName(ICatalogPictureService pictureService, string filename)
    {
        // Sanitize: only allow safe filenames (no path traversal)
        var safeName = Path.GetFileName(filename);
        if (string.IsNullOrEmpty(safeName) || safeName != filename)
            return TypedResults.BadRequest("Invalid filename");

        // Check if the picture exists in blob storage
        if (!await pictureService.ExistsAsync(safeName))
            return TypedResults.NotFound();

        try
        {
            var (stream, contentType, lastModified) = await pictureService.GetPictureAsync(safeName);
            return Results.Stream(stream, contentType, lastModified: lastModified);
        }
        catch (Exception)
        {
            return TypedResults.NotFound();
        }
    }

    public static async Task<IResult> GetItemPictureById(CatalogContext context, ICatalogPictureService pictureService, int catalogItemId)
    {
        var item = await context.CatalogItems.FindAsync(catalogItemId);

        if (item is null)
        {
            return TypedResults.NotFound();
        }

        // If PictureUrl is already an absolute URL (e.g. S3 URL uploaded via admin), redirect directly
        if (!string.IsNullOrEmpty(item.PictureUrl) &&
            (item.PictureUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
             item.PictureUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            return Results.Redirect(item.PictureUrl);
        }

        try
        {
            var (stream, contentType, lastModified) = await pictureService.GetPictureAsync(item.PictureFileName);
            return Results.Stream(stream, contentType, lastModified: lastModified);
        }
        catch (Exception)
        {
            // No image in storage — redirect to a deterministic Unsplash placeholder so clients
            // always get a real image instead of a broken/blank result.
            var unsplashUrl = $"https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=400&h=400&fit=crop&seed={catalogItemId}";
            return Results.Redirect(unsplashUrl);
        }
    }

    public static async Task<Results<BadRequest<string>, RedirectToRouteHttpResult, Ok<PaginatedItems<CatalogItem>>>> GetItemsBySemanticRelevance(
        [AsParameters] PaginationRequest paginationRequest,
        [AsParameters] CatalogServices services,
        string text)
    {
        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        if (!services.CatalogAI.IsEnabled)
        {
            return await GetItemsByName(paginationRequest, services, text);
        }

        // Create an embedding for the input search
        var vector = await services.CatalogAI.GetEmbeddingAsync(text);

        // Get the total number of items
        var totalItems = await services.Context.CatalogItems
            .LongCountAsync();

        // Get the next page of items, ordered by most similar (smallest distance) to the input search
        var allItems = await services.Context.CatalogItems
            .AsNoTracking()
            .ToListAsync();

        var rankedItems = allItems
            .Select(item => new
            {
                Item = item,
                Distance = CatalogEmbeddingMath.CosineDistance(item.Embedding, vector)
            })
            .OrderBy(result => result.Distance)
            .ToList();

        if (services.Logger.IsEnabled(LogLevel.Debug))
        {
            var itemsWithDistance = rankedItems
                .Skip(pageSize * pageIndex)
                .Take(pageSize)
                .ToList();

            services.Logger.LogDebug("Results from {text}: {results}", text, string.Join(", ", itemsWithDistance.Select(i => $"{i.Item.Name} => {i.Distance}")));
        }

        var itemsOnPage = rankedItems
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .Select(result => result.Item)
            .ToList();

        return TypedResults.Ok(new PaginatedItems<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage));
    }

    public static async Task<Ok<PaginatedItems<CatalogItem>>> GetItemsByBrandAndTypeId(
        [AsParameters] PaginationRequest paginationRequest,
        [AsParameters] CatalogServices services,
        int typeId,
        int? brandId)
    {
        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        IQueryable<CatalogItem> root = services.Context.CatalogItems
            .AsNoTracking()
            .Include(c => c.CatalogBrand);
        root = root.Where(c => c.CatalogTypeId == typeId);
        if (brandId is not null)
        {
            root = root.Where(c => c.CatalogBrandId == brandId);
        }

        var totalItems = await root
            .LongCountAsync();

        var itemsOnPage = await root
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToListAsync();

        foreach (var item in itemsOnPage)
            ResolvePictureUrl(item, services.PictureService);

        return TypedResults.Ok(new PaginatedItems<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage));
    }

    public static async Task<Ok<PaginatedItems<CatalogItem>>> GetItemsByBrandId(
        [AsParameters] PaginationRequest paginationRequest,
        [AsParameters] CatalogServices services,
        int? brandId)
    {
        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        IQueryable<CatalogItem> root = services.Context.CatalogItems
            .AsNoTracking()
            .Include(c => c.CatalogBrand);

        if (brandId is not null)
        {
            root = root.Where(ci => ci.CatalogBrandId == brandId);
        }

        var totalItems = await root
            .LongCountAsync();

        var itemsOnPage = await root
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToListAsync();

        foreach (var item in itemsOnPage)
            ResolvePictureUrl(item, services.PictureService);

        return TypedResults.Ok(new PaginatedItems<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage));
    }

    public static async Task<Ok<List<CatalogItem>>> GetNewArrivals(
        [AsParameters] CatalogServices services,
        int pageSize = 8)
    {
        var items = await services.Context.CatalogItems
            .Include(c => c.CatalogBrand)
            .OrderByDescending(c => c.DateAdded)
            .Take(pageSize)
            .ToListAsync();
        foreach (var item in items) ResolvePictureUrl(item, services.PictureService);
        return TypedResults.Ok(items);
    }

    public static async Task<Ok<List<CatalogItem>>> GetBestSellers(
        [AsParameters] CatalogServices services,
        int pageSize = 8)
    {
        var items = await services.Context.CatalogItems
            .Include(c => c.CatalogBrand)
            .OrderByDescending(c => c.OrderCount)
            .Take(pageSize)
            .ToListAsync();
        foreach (var item in items) ResolvePictureUrl(item, services.PictureService);
        return TypedResults.Ok(items);
    }

    public static async Task<Ok<List<CatalogItem>>> GetDeals(
        [AsParameters] CatalogServices services,
        int pageSize = 8)
    {
        var items = await services.Context.CatalogItems
            .Include(c => c.CatalogBrand)
            .Where(c => c.IsOnSale && c.SalePrice.HasValue)
            .OrderBy(c => c.SalePrice)
            .Take(pageSize)
            .ToListAsync();
        foreach (var item in items) ResolvePictureUrl(item, services.PictureService);
        return TypedResults.Ok(items);
    }

    public static async Task<Results<Created, NotFound<string>>> UpdateItem(
        [AsParameters] CatalogServices services,
        CatalogItem productToUpdate)
    {
        var catalogItem = await services.Context.CatalogItems.SingleOrDefaultAsync(i => i.Id == productToUpdate.Id);

        if (catalogItem == null)
        {
            return TypedResults.NotFound($"Item with id {productToUpdate.Id} not found.");
        }

        // Update current product
        var catalogEntry = services.Context.Entry(catalogItem);
        catalogEntry.CurrentValues.SetValues(productToUpdate);
        NormalizeStoredPictureUrl(catalogItem, services.PictureService);

        catalogItem.Embedding = await services.CatalogAI.GetEmbeddingAsync(catalogItem);

        var priceEntry = catalogEntry.Property(i => i.Price);

        if (priceEntry.IsModified) // Save product's data and publish integration event through the Event Bus if price has changed
        {
            //Create Integration Event to be published through the Event Bus
            var priceChangedEvent = new ProductPriceChangedIntegrationEvent(catalogItem.Id, productToUpdate.Price, priceEntry.OriginalValue);

            // Achieving atomicity between original Catalog database operation and the IntegrationEventLog thanks to a local transaction
            await services.EventService.SaveEventAndCatalogContextChangesAsync(priceChangedEvent);

            // Publish through the Event Bus and mark the saved event as published
            await services.EventService.PublishThroughEventBusAsync(priceChangedEvent);
        }
        else // Just save the updated product because the Product's Price hasn't changed.
        {
            await services.Context.SaveChangesAsync();
        }

        // Always notify SearchService of any catalog item change
        var updatedEvent = new CatalogItemUpdatedIntegrationEvent(
            catalogItem.Id, catalogItem.Name, catalogItem.Description ?? string.Empty,
            catalogItem.Price, catalogItem.SalePrice, catalogItem.IsOnSale, catalogItem.PictureUrl,
            catalogItem.CatalogTypeId, catalogItem.CatalogBrandId,
            catalogItem.AvailableStock, catalogItem.RestockThreshold, catalogItem.DateAdded, catalogItem.OrderCount);

        await services.EventService.SaveEventAndCatalogContextChangesAsync(updatedEvent);
        await services.EventService.PublishThroughEventBusAsync(updatedEvent);

        return TypedResults.Created($"/api/catalog/items/{productToUpdate.Id}");
    }

    public static async Task<Created> CreateItem(
        [AsParameters] CatalogServices services,
        CatalogItem product)
    {
        var item = new CatalogItem
        {
            CatalogBrandId = product.CatalogBrandId,
            CatalogTypeId = product.CatalogTypeId,
            Description = product.Description,
            Name = product.Name,
            PictureFileName = product.PictureFileName,
            PictureUrl = product.PictureUrl,
            Price = product.Price,
            AvailableStock = product.AvailableStock,
            RestockThreshold = product.RestockThreshold,
            MaxStockThreshold = product.MaxStockThreshold
        };
        NormalizeStoredPictureUrl(item, services.PictureService);
        item.Embedding = await services.CatalogAI.GetEmbeddingAsync(item);

        services.Context.CatalogItems.Add(item);
        await services.Context.SaveChangesAsync(); // Saves to get item.Id

        var createdEvent = new CatalogItemCreatedIntegrationEvent(
            item.Id, item.Name, item.Description ?? string.Empty,
            item.Price, item.SalePrice, item.IsOnSale, item.PictureUrl,
            item.CatalogTypeId, item.CatalogBrandId,
            item.AvailableStock, item.RestockThreshold, item.DateAdded, item.OrderCount);

        await services.EventService.SaveEventAndCatalogContextChangesAsync(createdEvent);
        await services.EventService.PublishThroughEventBusAsync(createdEvent);

        return TypedResults.Created($"/api/catalog/items/{item.Id}");
    }

    public static async Task<Results<NoContent, NotFound>> DeleteItemById(
        [AsParameters] CatalogServices services,
        int id)
    {
        var item = services.Context.CatalogItems.SingleOrDefault(x => x.Id == id);

        if (item is null)
        {
            return TypedResults.NotFound();
        }

        services.Context.CatalogItems.Remove(item);

        var deletedEvent = new CatalogItemDeletedIntegrationEvent(id);
        await services.EventService.SaveEventAndCatalogContextChangesAsync(deletedEvent);
        await services.EventService.PublishThroughEventBusAsync(deletedEvent);

        return TypedResults.NoContent();
    }

    private static string GetImageMimeTypeFromImageFileExtension(string extension) => extension switch
    {
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".bmp" => "image/bmp",
        ".tiff" => "image/tiff",
        ".wmf" => "image/wmf",
        ".jp2" => "image/jp2",
        ".svg" => "image/svg+xml",
        ".webp" => "image/webp",
        _ => "application/octet-stream",
    };

    public static async Task<IResult> UploadItemPicture(IFormFile file, ICatalogPictureService pictureService)
    {
        if (file == null || file.Length == 0)
            return Results.BadRequest("No file provided.");

        var allowed = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
        if (!allowed.Contains(file.ContentType.ToLower()))
            return Results.BadRequest("Invalid file type. Allowed: jpeg, png, webp, gif.");

        if (file.Length > 10 * 1024 * 1024)
            return Results.BadRequest("File too large. Maximum 10 MB.");

        // Sanitize filename
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var safeName = Path.GetFileNameWithoutExtension(file.FileName);
        safeName = string.Concat(safeName.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
        if (string.IsNullOrEmpty(safeName)) safeName = Guid.NewGuid().ToString("N")[..8];
        var fileName = safeName + ext;

        try
        {
            await using var stream = file.OpenReadStream();
            var uploadedFileName = await pictureService.UploadPictureAsync(stream, fileName, file.ContentType);
            return Results.Ok(new
            {
                FileName = uploadedFileName,
                PictureUrl = pictureService.GetPublicUrl(uploadedFileName)
            });
        }
        catch (Exception ex)
        {
            return Results.Problem($"Error uploading file: {ex.Message}");
        }
    }
}

internal record CreateCatalogTypeRequest(string Name);
internal record CreateCatalogBrandRequest(string Name);

// ── Review request / response records ───────────────────────────────────────

public record SubmitReviewRequest(
    string ReviewerName,
    string? ReviewerEmail,
    string Title,
    string Body,
    int Rating);

public record ReviewSummary(
    int CatalogItemId,
    int TotalReviews,
    double AverageRating,
    IReadOnlyDictionary<int, int> RatingCounts);

// ── Review handler methods ───────────────────────────────────────────────────

public static partial class CatalogApi
{
    public static async Task<Results<Ok<PaginatedItems<ProductReview>>, NotFound>> GetItemReviews(
        CatalogContext context,
        int id,
        [AsParameters] PaginationRequest paginationRequest)
    {
        var exists = await context.CatalogItems.AnyAsync(i => i.Id == id);
        if (!exists) return TypedResults.NotFound();

        var pageSize = paginationRequest.PageSize;
        var pageIndex = paginationRequest.PageIndex;

        var total = await context.ProductReviews
            .Where(r => r.CatalogItemId == id)
            .LongCountAsync();

        var reviews = await context.ProductReviews
            .Where(r => r.CatalogItemId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToListAsync();

        return TypedResults.Ok(new PaginatedItems<ProductReview>(pageIndex, pageSize, total, reviews));
    }

    public static async Task<Results<Ok<ReviewSummary>, NotFound>> GetItemReviewSummary(
        CatalogContext context,
        int id)
    {
        var exists = await context.CatalogItems.AnyAsync(i => i.Id == id);
        if (!exists) return TypedResults.NotFound();

        var reviews = await context.ProductReviews
            .Where(r => r.CatalogItemId == id)
            .ToListAsync();

        var total = reviews.Count;
        var average = total > 0 ? reviews.Average(r => r.Rating) : 0.0;
        var counts = Enumerable.Range(1, 5)
            .ToDictionary(star => star, star => reviews.Count(r => r.Rating == star));

        return TypedResults.Ok(new ReviewSummary(id, total, Math.Round(average, 1), counts));
    }

    public static async Task<Results<Created<ProductReview>, NotFound, BadRequest<string>>> SubmitItemReview(
        CatalogContext context,
        int id,
        SubmitReviewRequest request)
    {
        if (!await context.CatalogItems.AnyAsync(i => i.Id == id))
            return TypedResults.NotFound();

        if (string.IsNullOrWhiteSpace(request.ReviewerName))
            return TypedResults.BadRequest("Reviewer name is required.");

        if (string.IsNullOrWhiteSpace(request.Title))
            return TypedResults.BadRequest("Review title is required.");

        if (string.IsNullOrWhiteSpace(request.Body))
            return TypedResults.BadRequest("Review body is required.");

        if (request.Rating is < 1 or > 5)
            return TypedResults.BadRequest("Rating must be between 1 and 5.");

        var review = new ProductReview
        {
            CatalogItemId = id,
            ReviewerName = request.ReviewerName.Trim(),
            ReviewerEmail = request.ReviewerEmail?.Trim(),
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            Rating = request.Rating,
            CreatedAt = DateTime.UtcNow,
        };

        context.ProductReviews.Add(review);
        await context.SaveChangesAsync();

        return TypedResults.Created($"/api/catalog/items/{id}/reviews/{review.Id}", review);
    }

    public static async Task<Results<NoContent, NotFound>> DeleteItemReview(
        CatalogContext context,
        int id,
        int reviewId)
    {
        var review = await context.ProductReviews
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.CatalogItemId == id);

        if (review is null) return TypedResults.NotFound();

        context.ProductReviews.Remove(review);
        await context.SaveChangesAsync();

        return TypedResults.NoContent();
    }

    // ── Image gallery handler methods ────────────────────────────────────────

    public static async Task<Results<Ok<List<CatalogItemImage>>, NotFound>> GetItemImages(
        CatalogContext context,
        ICatalogPictureService pictureService,
        int id)
    {
        if (!await context.CatalogItems.AnyAsync(i => i.Id == id))
            return TypedResults.NotFound();

        var images = await context.CatalogItemImages
            .Where(img => img.CatalogItemId == id)
            .OrderBy(img => img.DisplayOrder)
            .ToListAsync();

        foreach (var image in images)
        {
            image.Url = ResolveStoredImageUrl(image, pictureService);
        }

        return TypedResults.Ok(images);
    }

    public static async Task<Results<Created<CatalogItemImage>, NotFound, BadRequest<string>>> UploadItemGalleryImage(
        CatalogContext context,
        ICatalogPictureService pictureService,
        int id,
        IFormFile file)
    {
        if (!await context.CatalogItems.AnyAsync(i => i.Id == id))
            return TypedResults.NotFound();

        if (file == null || file.Length == 0)
            return TypedResults.BadRequest("No file provided.");

        var allowed = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
        if (!allowed.Contains(file.ContentType.ToLower()))
            return TypedResults.BadRequest("Invalid file type. Allowed: jpeg, png, webp, gif.");

        if (file.Length > 10 * 1024 * 1024)
            return TypedResults.BadRequest("File too large. Maximum 10 MB.");

        // Build a unique, safe file name
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var baseName = Path.GetFileNameWithoutExtension(file.FileName);
        baseName = string.Concat(baseName.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
        if (string.IsNullOrEmpty(baseName)) baseName = "img";
        var fileName = $"product-{id}-{baseName}-{Guid.NewGuid():N[..6]}{ext}";

        await using var stream = file.OpenReadStream();
        var uploadedName = await pictureService.UploadPictureAsync(stream, fileName, file.ContentType);

        // Determine next display order
        var nextOrder = await context.CatalogItemImages
            .Where(img => img.CatalogItemId == id)
            .Select(img => (int?)img.DisplayOrder)
            .MaxAsync() ?? -1;

        var isFirst = nextOrder < 0;

        var publicImageUrl = pictureService.GetPublicUrl(uploadedName);

        var image = new CatalogItemImage
        {
            CatalogItemId = id,
            FileName = uploadedName,
            Url = publicImageUrl,
            IsMain = isFirst,
            DisplayOrder = nextOrder + 1,
            CreatedAt = DateTime.UtcNow,
        };

        // If this is the first gallery image, sync the legacy PictureFileName/PictureUrl on the parent
        if (isFirst)
        {
            var parent = await context.CatalogItems.FindAsync(id);
            if (parent != null)
            {
                parent.PictureFileName = uploadedName;
                parent.PictureUrl = publicImageUrl;
            }
        }

        context.CatalogItemImages.Add(image);
        await context.SaveChangesAsync();

        return TypedResults.Created($"/api/catalog/items/{id}/images/{image.Id}", image);
    }

    public static async Task<Results<NoContent, NotFound, BadRequest<string>>> SetMainImage(
        CatalogContext context,
        ICatalogPictureService pictureService,
        int id,
        int imageId)
    {
        var images = await context.CatalogItemImages
            .Where(img => img.CatalogItemId == id)
            .ToListAsync();

        if (!images.Any()) return TypedResults.NotFound();

        var target = images.SingleOrDefault(img => img.Id == imageId);
        if (target == null)
            return TypedResults.BadRequest($"Image {imageId} does not belong to product {id}.");

        foreach (var img in images)
            img.IsMain = img.Id == imageId;

        // Sync legacy fields
        var parent = await context.CatalogItems.FindAsync(id);
        if (parent != null)
        {
            parent.PictureFileName = target.FileName;
            parent.PictureUrl = ResolveStoredImageUrl(target, pictureService);
        }

        await context.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    public static async Task<Results<NoContent, NotFound, BadRequest<string>>> ReorderImages(
        CatalogContext context,
        int id,
        int[] orderedImageIds)
    {
        var images = await context.CatalogItemImages
            .Where(img => img.CatalogItemId == id)
            .ToListAsync();

        if (!images.Any()) return TypedResults.NotFound();

        if (orderedImageIds.Length != images.Count)
            return TypedResults.BadRequest("orderedImageIds must contain every image ID for this product exactly once.");

        for (int i = 0; i < orderedImageIds.Length; i++)
        {
            var img = images.SingleOrDefault(x => x.Id == orderedImageIds[i]);
            if (img == null)
                return TypedResults.BadRequest($"Image ID {orderedImageIds[i]} not found for product {id}.");
            img.DisplayOrder = i;
        }

        await context.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    public static async Task<Results<NoContent, NotFound>> DeleteItemImage(
        CatalogContext context,
        ICatalogPictureService pictureService,
        int id,
        int imageId)
    {
        var image = await context.CatalogItemImages
            .SingleOrDefaultAsync(img => img.CatalogItemId == id && img.Id == imageId);

        if (image == null) return TypedResults.NotFound();

        var wasMain = image.IsMain;

        context.CatalogItemImages.Remove(image);
        await context.SaveChangesAsync();

        // Try to delete from storage (best-effort)
        try { await pictureService.DeletePictureAsync(image.FileName); } catch { /* ignored */ }

        // If the deleted image was main, promote the next one
        if (wasMain)
        {
            var next = await context.CatalogItemImages
                .Where(img => img.CatalogItemId == id)
                .OrderBy(img => img.DisplayOrder)
                .FirstOrDefaultAsync();

            if (next != null)
            {
                next.IsMain = true;
                var parent = await context.CatalogItems.FindAsync(id);
                if (parent != null)
                {
                    parent.PictureFileName = next.FileName;
                    parent.PictureUrl = ResolveStoredImageUrl(next, pictureService);
                }
                await context.SaveChangesAsync();
            }
        }

        return TypedResults.NoContent();
    }

}

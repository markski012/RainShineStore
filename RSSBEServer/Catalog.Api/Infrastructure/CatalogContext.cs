using Microsoft.EntityFrameworkCore;
using RainShineStore.Catalog.Api.Infrastructure.EntityConfigurations;
using RainShineStore.Catalog.Api.Model;
using RainShineStore.IntegrationEventLogEF;

namespace RainShineStore.Catalog.Api.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Catalog.API' project directory:
///
/// dotnet ef migrations add --context CatalogContext [migration-name]
/// </remarks>
public class CatalogContext : DbContext
{
    public CatalogContext(DbContextOptions<CatalogContext> options, IConfiguration configuration) : base(options)
    {
    }

    public DbSet<CatalogItem> CatalogItems { get; set; }
    public DbSet<CatalogBrand> CatalogBrands { get; set; }
    public DbSet<CatalogType> CatalogTypes { get; set; }
    public DbSet<ProductReview> ProductReviews { get; set; }
    public DbSet<CatalogItemImage> CatalogItemImages { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfiguration(new CatalogBrandEntityTypeConfiguration());
        builder.ApplyConfiguration(new CatalogTypeEntityTypeConfiguration());
        builder.ApplyConfiguration(new CatalogItemEntityTypeConfiguration());
        builder.ApplyConfiguration(new ProductReviewEntityTypeConfiguration());
        builder.ApplyConfiguration(new CatalogItemImageEntityTypeConfiguration());

        // Add the outbox table to this context
        builder.UseIntegrationEventLogs();
    }
}

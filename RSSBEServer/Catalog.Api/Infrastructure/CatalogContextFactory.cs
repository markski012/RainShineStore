using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Catalog.Api.Infrastructure;

public class CatalogContextFactory : IDesignTimeDbContextFactory<CatalogContext>
{
    public CatalogContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CatalogContext>();
        // Design-time only — real connection string injected at runtime via Aspire/configuration.
        optionsBuilder.UseSqlServer(
            "Server=.\\RSMITSQL;Database=catalogdb;Integrated Security=true;TrustServerCertificate=true;");
        var config = new ConfigurationBuilder().Build();
        return new CatalogContext(optionsBuilder.Options, config);
    }
}

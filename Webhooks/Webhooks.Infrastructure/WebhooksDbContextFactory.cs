using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Webhooks.Infrastructure;

public class WebhooksDbContextFactory : IDesignTimeDbContextFactory<WebhooksDbContext>
{
    public WebhooksDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<WebhooksDbContext>();
        // Design-time only — real connection string injected at runtime via configuration.
        optionsBuilder.UseSqlServer(
            "Server=localhost\\RSMITSQL;Database=webhooksdb;Integrated Security=true;TrustServerCertificate=true;");
        return new WebhooksDbContext(optionsBuilder.Options);
    }
}

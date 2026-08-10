using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Admin.Infrastructure;

public class AdminDbContextFactory : IDesignTimeDbContextFactory<AdminDbContext>
{
    public AdminDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AdminDbContext>();
        // Design-time only — real connection string injected at runtime via configuration.
        optionsBuilder.UseSqlServer(
            "Server=localhost\\RSMITSQL;Database=RsstorEntities;Integrated Security=true;TrustServerCertificate=true;");
        return new AdminDbContext(optionsBuilder.Options);
    }
}

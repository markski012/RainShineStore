using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Delivery.Infrastructure;

public class DeliveryDbContextFactory : IDesignTimeDbContextFactory<DeliveryDbContext>
{
    public DeliveryDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DeliveryDbContext>();
        // Design-time only — real connection string injected at runtime via configuration.
        optionsBuilder.UseSqlServer(
            "Server=localhost\\RSMITSQL;Database=deliverydb;Integrated Security=true;TrustServerCertificate=true;");
        return new DeliveryDbContext(optionsBuilder.Options);
    }
}

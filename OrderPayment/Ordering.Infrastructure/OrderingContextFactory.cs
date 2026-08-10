using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Ordering.Infrastructure
{
    public class OrderingContextFactory : IDesignTimeDbContextFactory<OrderingContext>
    {
        public OrderingContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<OrderingContext>();
            // Design-time only — real connection string injected at runtime via Aspire/configuration.
            optionsBuilder.UseSqlServer(
                "Server=.\\RSMITSQL;Database=orderingdb;Integrated Security=true;TrustServerCertificate=true;");
            return new OrderingContext(optionsBuilder.Options);
        }
    }
}

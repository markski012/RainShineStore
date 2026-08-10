using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RainShineStore.Chat.Infrastructure;

public class ChatDbContextFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    public ChatDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ChatDbContext>();
        // Design-time only — real connection string injected at runtime via configuration.
        optionsBuilder.UseSqlServer(
            "Server=localhost\\RSMITSQL;Database=chatdb;Integrated Security=true;TrustServerCertificate=true;");
        return new ChatDbContext(optionsBuilder.Options);
    }
}

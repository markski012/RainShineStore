using Microsoft.EntityFrameworkCore;
using RainShineStore.Admin.Domain;
using RainShineStore.Admin.Infrastructure.EntityConfigurations;

namespace RainShineStore.Admin.Infrastructure;

/// <remarks>
/// Add migrations using the following command inside the 'Admin.Infrastructure' project directory:
///
/// dotnet ef migrations add --startup-project ..\..\RSSBEServer\Admin.Api --context AdminDbContext [migration-name]
/// </remarks>
public class AdminDbContext(DbContextOptions<AdminDbContext> options) : DbContext(options)
{
    public DbSet<AdminRole> AdminRoles => Set<AdminRole>();

    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("admin");

        modelBuilder.ApplyConfiguration(new AdminRoleEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new AdminUserEntityTypeConfiguration());
        modelBuilder.ApplyConfiguration(new AdminAuditLogEntityTypeConfiguration());
    }
}

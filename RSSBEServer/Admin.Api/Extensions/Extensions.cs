using Microsoft.EntityFrameworkCore;
using RainShineStore.Admin.Domain;
using RainShineStore.Admin.Infrastructure;
using RainShineStore.ServiceDefaults;

namespace RainShineStore.Admin.Api.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // Pooling is disabled to match the DbContext constructor pattern used across the
        // solution (single DbContextOptions<T> constructor).
        builder.Services.AddDbContext<AdminDbContext>(options =>
        {
            options.UseSqlServer(builder.Configuration.GetConnectionString("admindb"));
        });
        builder.EnrichSqlServerDbContext<AdminDbContext>();

        builder.Services.AddMigration<AdminDbContext, AdminDbContextSeed>();

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<AdminDbContext>("database", tags: ["ready"]);

        builder.AddDefaultAuthentication();
    }
}

internal class AdminDbContextSeed : IDbSeeder<AdminDbContext>
{
    public async Task SeedAsync(AdminDbContext context)
    {
        if (!await context.AdminRoles.AnyAsync())
        {
            context.AdminRoles.Add(new AdminRole
            {
                Name = "Super Admin",
                Slug = "super-admin",
                Description = "Full access to all administrative functions."
            });

            await context.SaveChangesAsync();
        }
    }
}

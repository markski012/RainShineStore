using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Admin.Domain;
using RainShineStore.Admin.Infrastructure;

namespace RainShineStore.Admin.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/admin/[controller]")]
public class AdminUsersController(AdminDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AdminUser>>> GetAll(CancellationToken cancellationToken)
    {
        var users = await dbContext.AdminUsers
            .Include(u => u.Role)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<AdminUser>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var user = await dbContext.AdminUsers
            .Include(u => u.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Slug == slug, cancellationToken);

        return user is null ? NotFound() : Ok(user);
    }
}

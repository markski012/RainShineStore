using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Webhooks.Domain;
using RainShineStore.Webhooks.Infrastructure;

namespace RainShineStore.Webhooks.Api.Controllers;

[ApiController]
[Route("api/webhooks/[controller]")]
public class WebhookEndpointsController(WebhooksDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WebhookEndpoint>>> GetAll(CancellationToken cancellationToken)
    {
        var endpoints = await dbContext.WebhookEndpoints
            .Include(e => e.Subscriptions)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(endpoints);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<WebhookEndpoint>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var endpoint = await dbContext.WebhookEndpoints
            .Include(e => e.Subscriptions)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Slug == slug, cancellationToken);

        return endpoint is null ? NotFound() : Ok(endpoint);
    }
}

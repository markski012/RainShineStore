using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RainShineStore.Delivery.Domain;
using RainShineStore.Delivery.Infrastructure;

namespace RainShineStore.Delivery.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/delivery/[controller]")]
public class DeliveriesController(DeliveryDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Domain.Delivery>>> GetAll(CancellationToken cancellationToken)
    {
        var deliveries = await dbContext.Deliveries
            .Include(d => d.Driver)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(deliveries);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<Domain.Delivery>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var delivery = await dbContext.Deliveries
            .Include(d => d.Driver)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Slug == slug, cancellationToken);

        return delivery is null ? NotFound() : Ok(delivery);
    }
}

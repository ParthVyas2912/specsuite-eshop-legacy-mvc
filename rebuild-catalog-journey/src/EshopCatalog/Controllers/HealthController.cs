using EshopCatalog.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EshopCatalog.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    private readonly CatalogDbContext _dbContext;

    public HealthController(CatalogDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("/health")]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var itemCount = await _dbContext.CatalogItems.LongCountAsync(cancellationToken);
        return Ok(new
        {
            status = "ok",
            catalogItems = itemCount
        });
    }
}

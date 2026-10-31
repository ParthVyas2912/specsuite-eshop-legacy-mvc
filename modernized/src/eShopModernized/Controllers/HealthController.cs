using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

[ApiController]
public sealed class HealthController : ControllerBase
{
    [HttpGet("/health")]
    public IActionResult Get()
    {
        return Ok();
    }
}

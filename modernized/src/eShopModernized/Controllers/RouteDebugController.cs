using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

[ApiController]
public class RouteDebugController(ICatalogService service) : ControllerBase
{
    [HttpGet("__debug/catalog-items")]
    public IActionResult GetCatalogItemIds()
    {
        var ids = new[] { 1, 2, 3, 4, 5, 10, 9999 }
            .Select(id => new { id, exists = service.FindCatalogItem(id) != null })
            .ToList();
        return Ok(ids);
    }

    [HttpGet("__debug/pic/{catalogItemId:int}")]
    public IActionResult GetPictureProbe(int catalogItemId)
    {
        var item = service.FindCatalogItem(catalogItemId);
        if (item == null)
        {
            return NotFound(new { route = "probe", catalogItemId, item = "missing" });
        }

        return Ok(new
        {
            route = "probe",
            catalogItemId,
            item.Id,
            item.PictureFileName
        });
    }
}

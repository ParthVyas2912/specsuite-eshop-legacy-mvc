using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

[ApiController]
[Route("webapi/[controller]")]
public class BrandsController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var brands = service.GetCatalogBrands();
        return Ok(brands);
    }

    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        var brands = service.GetCatalogBrands();
        var brand = brands.FirstOrDefault(x => x.Id == id);
        if (brand == null)
        {
            return NotFound();
        }

        return Ok(brand);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var brandToDelete = service.GetCatalogBrands().FirstOrDefault(x => x.Id == id);
        if (brandToDelete == null)
        {
            return NotFound();
        }

        return Ok();
    }
}

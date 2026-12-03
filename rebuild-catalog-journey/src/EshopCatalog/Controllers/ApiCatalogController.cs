using EshopCatalog.Configuration;
using EshopCatalog.Models;
using EshopCatalog.Services;
using Microsoft.AspNetCore.Mvc;

namespace EshopCatalog.Controllers;

[ApiController]
[Route("api/catalog")]
public class ApiCatalogController : ControllerBase
{
    private readonly ICatalogService _service;
    private readonly AppDataPaths _paths;

    public ApiCatalogController(ICatalogService service, AppDataPaths paths)
    {
        _service = service;
        _paths = paths;
    }

    [HttpGet]
    public IActionResult GetCatalog([FromQuery] int pageSize = 10, [FromQuery] int pageIndex = 0)
    {
        if (pageSize <= 0 || pageIndex < 0)
        {
            return BadRequest(new { message = "pageSize must be positive and pageIndex must be non-negative." });
        }

        var result = _service.GetCatalogItemsPaginated(pageSize, pageIndex);
        return Ok(new
        {
            actualPage = result.ActualPage,
            itemsPerPage = result.ItemsPerPage,
            totalItems = result.TotalItems,
            totalPages = result.TotalPages,
            data = result.Data.Select(ProjectItem)
        });
    }

    [HttpGet("{id:int}")]
    public IActionResult GetCatalogItem(int id)
    {
        var item = _service.FindCatalogItem(id);
        if (item is null)
        {
            return NotFound(new { message = $"Catalog item {id} was not found." });
        }

        return Ok(ProjectItem(item));
    }

    [HttpGet("{id:int}/picture")]
    public IActionResult GetPicture(int id)
    {
        var item = _service.FindCatalogItem(id);
        if (item is null)
        {
            return NotFound();
        }

        var requested = Path.Combine(_paths.PicturesDirectory, item.PictureFileName);
        var fallback = Path.Combine(_paths.PicturesDirectory, CatalogItem.DefaultPictureName);
        var path = System.IO.File.Exists(requested) ? requested : fallback;
        return PhysicalFile(path, "image/png");
    }

    private static object ProjectItem(CatalogItem item)
    {
        return new
        {
            id = item.Id,
            name = item.Name,
            description = item.Description,
            price = item.Price,
            pictureFileName = item.PictureFileName,
            pictureUri = item.PictureUri,
            catalogTypeId = item.CatalogTypeId,
            catalogType = new { id = item.CatalogType.Id, type = item.CatalogType.Type },
            catalogBrandId = item.CatalogBrandId,
            catalogBrand = new { id = item.CatalogBrand.Id, brand = item.CatalogBrand.Brand },
            availableStock = item.AvailableStock,
            restockThreshold = item.RestockThreshold,
            maxStockThreshold = item.MaxStockThreshold,
            onReorder = item.OnReorder
        };
    }
}

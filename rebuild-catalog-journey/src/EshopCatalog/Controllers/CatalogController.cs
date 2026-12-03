using EshopCatalog.Models;
using EshopCatalog.Services;
using EshopCatalog.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EshopCatalog.Controllers;

public class CatalogController : Controller
{
    private readonly ICatalogService _service;
    private readonly ILogger<CatalogController> _logger;

    public CatalogController(ICatalogService service, ILogger<CatalogController> logger)
    {
        _service = service;
        _logger = logger;
    }

    public IActionResult Index(int pageSize = 10, int pageIndex = 0)
    {
        _logger.LogInformation("Now loading... /Catalog/Index?pageSize={PageSize}&pageIndex={PageIndex}", pageSize, pageIndex);
        var paginatedItems = _service.GetCatalogItemsPaginated(pageSize, pageIndex);
        return View(paginatedItems);
    }

    public IActionResult Details(int? id)
    {
        _logger.LogInformation("Now loading... /Catalog/Details?id={Id}", id);
        if (id is null)
        {
            return NotFound();
        }

        var catalogItem = _service.FindCatalogItem(id.Value);
        if (catalogItem is null)
        {
            return NotFound();
        }

        return View(catalogItem);
    }

    public IActionResult Create()
    {
        _logger.LogInformation("Now loading... /Catalog/Create");
        return View(BuildFormViewModel(new CatalogFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CatalogFormViewModel catalogItem, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Now processing... /Catalog/Create?catalogItemName={CatalogItemName}", catalogItem.Name);
        if (ModelState.IsValid)
        {
            await _service.CreateCatalogItemAsync(catalogItem.ToCatalogItem(), cancellationToken);
            return RedirectToAction(nameof(Index));
        }

        return View(BuildFormViewModel(catalogItem));
    }

    public IActionResult Edit(int? id)
    {
        _logger.LogInformation("Now loading... /Catalog/Edit?id={Id}", id);
        if (id is null)
        {
            return StatusCode(StatusCodes.Status400BadRequest);
        }

        var catalogItem = _service.FindCatalogItem(id.Value);
        if (catalogItem is null)
        {
            return NotFound();
        }

        return View(BuildFormViewModel(CatalogFormViewModel.FromCatalogItem(catalogItem)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CatalogFormViewModel catalogItem, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Now processing... /Catalog/Edit?id={Id}", catalogItem.Id);
        if (ModelState.IsValid)
        {
            await _service.UpdateCatalogItemAsync(catalogItem.ToCatalogItem(), cancellationToken);
            return RedirectToAction(nameof(Index));
        }

        return View(BuildFormViewModel(catalogItem));
    }

    public IActionResult Delete(int? id)
    {
        _logger.LogInformation("Now loading... /Catalog/Delete?id={Id}", id);
        if (id is null)
        {
            return StatusCode(StatusCodes.Status400BadRequest);
        }

        var catalogItem = _service.FindCatalogItem(id.Value);
        if (catalogItem is null)
        {
            return NotFound();
        }

        return View(catalogItem);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Now processing... /Catalog/DeleteConfirmed?id={Id}", id);
        var catalogItem = _service.FindCatalogItem(id);
        if (catalogItem is null)
        {
            return NotFound();
        }

        await _service.RemoveCatalogItemAsync(catalogItem, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Error()
    {
        return View();
    }

    private CatalogFormViewModel BuildFormViewModel(CatalogFormViewModel model)
    {
        model.BrandOptions = _service.GetCatalogBrands()
            .Select(brand => new SelectListItem(brand.Brand, brand.Id.ToString(), brand.Id == model.CatalogBrandId))
            .ToList();
        model.TypeOptions = _service.GetCatalogTypes()
            .Select(type => new SelectListItem(type.Type, type.Id.ToString(), type.Id == model.CatalogTypeId))
            .ToList();
        return model;
    }
}

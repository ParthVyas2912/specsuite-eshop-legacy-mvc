using eShopModernized.Models;
using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace eShopModernized.Controllers;

public class CatalogController(ICatalogService service) : Controller
{
    public IActionResult Index(int pageSize = 10, int pageIndex = 0)
    {
        var paginatedItems = service.GetCatalogItemsPaginated(pageSize, pageIndex);
        ChangeUriPlaceholder(paginatedItems.Data);
        return View(paginatedItems);
    }

    public IActionResult Details(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }

        var catalogItem = service.FindCatalogItem(id.Value);
        if (catalogItem == null)
        {
            return NotFound();
        }

        AddUriPlaceHolder(catalogItem);
        return View(catalogItem);
    }

    public IActionResult Create()
    {
        PopulateSelectLists();
        return View(new CatalogItem());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Description,Price,PictureFileName,CatalogTypeId,CatalogBrandId,AvailableStock,RestockThreshold,MaxStockThreshold,OnReorder")] CatalogItem catalogItem)
    {
        ModelState.Remove(nameof(CatalogItem.CatalogBrand));
        ModelState.Remove(nameof(CatalogItem.CatalogType));
        ModelState.Remove(nameof(CatalogItem.PictureUri));

        if (ModelState.IsValid)
        {
            await service.CreateCatalogItemAsync(catalogItem);
            return RedirectToAction(nameof(Index));
        }

        PopulateSelectLists(catalogItem.CatalogBrandId, catalogItem.CatalogTypeId);
        return View(catalogItem);
    }

    public IActionResult Edit(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }

        var catalogItem = service.FindCatalogItem(id.Value);
        if (catalogItem == null)
        {
            return NotFound();
        }

        AddUriPlaceHolder(catalogItem);
        PopulateSelectLists(catalogItem.CatalogBrandId, catalogItem.CatalogTypeId);
        return View(catalogItem);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Name,Description,Price,PictureFileName,CatalogTypeId,CatalogBrandId,AvailableStock,RestockThreshold,MaxStockThreshold,OnReorder")] CatalogItem catalogItem)
    {
        ModelState.Remove(nameof(CatalogItem.CatalogBrand));
        ModelState.Remove(nameof(CatalogItem.CatalogType));
        ModelState.Remove(nameof(CatalogItem.PictureUri));

        if (ModelState.IsValid)
        {
            await service.UpdateCatalogItemAsync(catalogItem);
            return RedirectToAction(nameof(Index));
        }

        PopulateSelectLists(catalogItem.CatalogBrandId, catalogItem.CatalogTypeId);
        return View(catalogItem);
    }

    public IActionResult Delete(int? id)
    {
        if (id == null)
        {
            return BadRequest();
        }

        var catalogItem = service.FindCatalogItem(id.Value);
        if (catalogItem == null)
        {
            return NotFound();
        }

        AddUriPlaceHolder(catalogItem);
        return View(catalogItem);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var catalogItem = service.FindCatalogItem(id);
        if (catalogItem != null)
        {
            await service.RemoveCatalogItemAsync(catalogItem);
        }

        return RedirectToAction(nameof(Index));
    }

    private void ChangeUriPlaceholder(IEnumerable<CatalogItem> items)
    {
        foreach (var catalogItem in items)
        {
            AddUriPlaceHolder(catalogItem);
        }
    }

    private void AddUriPlaceHolder(CatalogItem item)
    {
        item.PictureUri = Url.RouteUrl(
            routeName: null,
            values: new { controller = "Pic", action = nameof(PicController.Index), catalogItemId = item.Id },
            protocol: Request.Scheme)
            ?? $"/items/{item.Id}/pic";
    }

    private void PopulateSelectLists(int? selectedBrandId = null, int? selectedTypeId = null)
    {
        ViewBag.CatalogBrandId = new SelectList(service.GetCatalogBrands(), "Id", "Brand", selectedBrandId);
        ViewBag.CatalogTypeId = new SelectList(service.GetCatalogTypes(), "Id", "Type", selectedTypeId);
    }
}

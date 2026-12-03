using EshopCatalog.Configuration;
using EshopCatalog.Data;
using EshopCatalog.Data.Seed;
using EshopCatalog.Models;
using EshopCatalog.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EshopCatalog.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly CatalogDbContext _db;
    private readonly CatalogIdGenerator _indexGenerator;
    private readonly AppDataPaths _paths;

    public CatalogService(CatalogDbContext db, CatalogIdGenerator indexGenerator, AppDataPaths paths)
    {
        _db = db;
        _indexGenerator = indexGenerator;
        _paths = paths;
    }

    public PaginatedItemsViewModel<CatalogItem> GetCatalogItemsPaginated(int pageSize, int pageIndex)
    {
        var totalItems = _db.CatalogItems.LongCount();
        var itemsOnPage = _db.CatalogItems
            .Include(c => c.CatalogBrand)
            .Include(c => c.CatalogType)
            .OrderBy(c => c.Id)
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToList();

        ChangeUriPlaceholder(itemsOnPage);
        return new PaginatedItemsViewModel<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage);
    }

    public CatalogItem? FindCatalogItem(int id)
    {
        var item = _db.CatalogItems
            .Include(c => c.CatalogBrand)
            .Include(c => c.CatalogType)
            .FirstOrDefault(ci => ci.Id == id);

        if (item is not null)
        {
            AddUriPlaceHolder(item);
        }

        return item;
    }

    public IEnumerable<CatalogType> GetCatalogTypes()
    {
        return _db.CatalogTypes.AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    public IEnumerable<CatalogBrand> GetCatalogBrands()
    {
        return _db.CatalogBrands.AsNoTracking().OrderBy(x => x.Id).ToList();
    }

    public async Task CreateCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default)
    {
        catalogItem.Id = await _indexGenerator.GetNextSequenceValueAsync(_db, cancellationToken);
        _db.CatalogItems.Add(catalogItem);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default)
    {
        _db.Entry(catalogItem).State = EntityState.Modified;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default)
    {
        _db.CatalogItems.Remove(catalogItem);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public void Dispose()
    {
        _db.Dispose();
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
        item.PictureUri = $"/api/catalog/{item.Id}/picture";
        var filePath = Path.Combine(_paths.PicturesDirectory, item.PictureFileName);
        if (!File.Exists(filePath))
        {
            item.PictureFileName = CatalogItem.DefaultPictureName;
            item.PictureUri = $"/api/catalog/{item.Id}/picture";
        }
    }
}

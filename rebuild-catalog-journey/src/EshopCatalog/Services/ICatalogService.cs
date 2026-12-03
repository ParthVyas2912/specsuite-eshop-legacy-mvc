using EshopCatalog.Models;
using EshopCatalog.ViewModels;

namespace EshopCatalog.Services;

public interface ICatalogService : IDisposable
{
    PaginatedItemsViewModel<CatalogItem> GetCatalogItemsPaginated(int pageSize, int pageIndex);

    CatalogItem? FindCatalogItem(int id);

    IEnumerable<CatalogType> GetCatalogTypes();

    IEnumerable<CatalogBrand> GetCatalogBrands();

    Task CreateCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default);

    Task UpdateCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default);

    Task RemoveCatalogItemAsync(CatalogItem catalogItem, CancellationToken cancellationToken = default);
}

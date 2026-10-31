using eShopModernized.Models;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Data;

public static class CatalogSeedData
{
    public static async Task InitializeAsync(CatalogContext context)
    {
        if (await context.CatalogBrands.AnyAsync())
        {
            return;
        }

        var brands = new[]
        {
            new CatalogBrand { Id = 1, Brand = "Contoso" },
            new CatalogBrand { Id = 2, Brand = "Fabrikam" }
        };

        var types = new[]
        {
            new CatalogType { Id = 1, Type = "Mug" },
            new CatalogType { Id = 2, Type = "T-Shirt" }
        };

        var items = new[]
        {
            new CatalogItem
            {
                Id = 1,
                Name = "Blue Mug",
                Description = "Blue branded mug",
                Price = 12.50m,
                PictureFileName = CatalogItem.DefaultPictureName,
                CatalogBrandId = 1,
                CatalogTypeId = 1,
                AvailableStock = 10,
                RestockThreshold = 2,
                MaxStockThreshold = 20,
                OnReorder = false
            },
            new CatalogItem
            {
                Id = 2,
                Name = "Black T-Shirt",
                Description = "Black shirt",
                Price = 22.00m,
                PictureFileName = CatalogItem.DefaultPictureName,
                CatalogBrandId = 2,
                CatalogTypeId = 2,
                AvailableStock = 8,
                RestockThreshold = 2,
                MaxStockThreshold = 16,
                OnReorder = false
            }
        };

        await context.CatalogBrands.AddRangeAsync(brands);
        await context.CatalogTypes.AddRangeAsync(types);
        await context.CatalogItems.AddRangeAsync(items);
        await context.SaveChangesAsync();
    }
}

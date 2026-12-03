using EshopCatalog.Models;

namespace EshopCatalog.Data.Seed;

public static class PreconfiguredData
{
    public static IReadOnlyList<CatalogItem> GetPreconfiguredCatalogItems()
    {
        return
        [
            new CatalogItem { Id = 1, Name = ".NET Bot Black Hoodie", Description = ".NET Bot Black Hoodie", Price = 19.5m, PictureFileName = "1.png", CatalogBrandId = 2, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 2, Name = ".NET Black & White Mug", Description = ".NET Black & White Mug", Price = 8.5m, PictureFileName = "2.png", CatalogBrandId = 2, CatalogTypeId = 1, AvailableStock = 100 },
            new CatalogItem { Id = 3, Name = "Prism White T-Shirt", Description = "Prism White T-Shirt", Price = 12m, PictureFileName = "3.png", CatalogBrandId = 5, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 4, Name = ".NET Foundation T-shirt", Description = ".NET Foundation T-shirt", Price = 12m, PictureFileName = "4.png", CatalogBrandId = 2, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 5, Name = "Roslyn Red Sheet", Description = "Roslyn Red Sheet", Price = 8.5m, PictureFileName = "5.png", CatalogBrandId = 5, CatalogTypeId = 3, AvailableStock = 100 },
            new CatalogItem { Id = 6, Name = ".NET Blue Hoodie", Description = ".NET Blue Hoodie", Price = 12m, PictureFileName = "6.png", CatalogBrandId = 2, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 7, Name = "Roslyn Red T-Shirt", Description = "Roslyn Red T-Shirt", Price = 12m, PictureFileName = "7.png", CatalogBrandId = 5, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 8, Name = "Kudu Purple Hoodie", Description = "Kudu Purple Hoodie", Price = 8.5m, PictureFileName = "8.png", CatalogBrandId = 5, CatalogTypeId = 2, AvailableStock = 100 },
            new CatalogItem { Id = 9, Name = "Cup<T> White Mug", Description = "Cup<T> White Mug", Price = 12m, PictureFileName = "9.png", CatalogBrandId = 5, CatalogTypeId = 1, AvailableStock = 100 },
            new CatalogItem { Id = 10, Name = ".NET Foundation Sheet", Description = ".NET Foundation Sheet", Price = 12m, PictureFileName = "10.png", CatalogBrandId = 2, CatalogTypeId = 3, AvailableStock = 100 },
            new CatalogItem { Id = 11, Name = "Cup<T> Sheet", Description = "Cup<T> Sheet", Price = 8.5m, PictureFileName = "11.png", CatalogBrandId = 2, CatalogTypeId = 3, AvailableStock = 100 },
            new CatalogItem { Id = 12, Name = "Prism White TShirt", Description = "Prism White TShirt", Price = 12m, PictureFileName = "12.png", CatalogBrandId = 5, CatalogTypeId = 2, AvailableStock = 100 }
        ];
    }

    public static IReadOnlyList<CatalogBrand> GetPreconfiguredCatalogBrands()
    {
        return
        [
            new CatalogBrand { Id = 1, Brand = "Azure" },
            new CatalogBrand { Id = 2, Brand = ".NET" },
            new CatalogBrand { Id = 3, Brand = "Visual Studio" },
            new CatalogBrand { Id = 4, Brand = "SQL Server" },
            new CatalogBrand { Id = 5, Brand = "Other" }
        ];
    }

    public static IReadOnlyList<CatalogType> GetPreconfiguredCatalogTypes()
    {
        return
        [
            new CatalogType { Id = 1, Type = "Mug" },
            new CatalogType { Id = 2, Type = "T-Shirt" },
            new CatalogType { Id = 3, Type = "Sheet" },
            new CatalogType { Id = 4, Type = "USB Memory Stick" }
        ];
    }
}

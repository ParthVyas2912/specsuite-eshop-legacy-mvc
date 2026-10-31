using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using eShopModernized.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace eShopModernized.Data;

public static class CatalogSeedData
{
    private static readonly string[] RequiredCatalogItemHeaders = ["catalogtypename", "catalogbrandname", "description", "name", "price", "picturefilename"];
    private static readonly string[] OptionalCatalogItemHeaders = ["availablestock", "restockthreshold", "maxstockthreshold", "onreorder"];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var idGenerator = scope.ServiceProvider.GetRequiredService<ICatalogItemIdGenerator>();

        await dbContext.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        var useCustomizationData = bool.TryParse(configuration["UseCustomizationData"], out var parsed) && parsed;
        var contentRootPath = environment.ContentRootPath;

        if (!await dbContext.CatalogTypes.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            var catalogTypes = useCustomizationData
                ? GetCatalogTypesFromFile(contentRootPath)
                : GetPreconfiguredCatalogTypes();

            dbContext.CatalogTypes.AddRange(catalogTypes);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!await dbContext.CatalogBrands.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            var catalogBrands = useCustomizationData
                ? GetCatalogBrandsFromFile(contentRootPath)
                : GetPreconfiguredCatalogBrands();

            dbContext.CatalogBrands.AddRange(catalogBrands);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!await dbContext.CatalogItems.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            var catalogItems = useCustomizationData
                ? await GetCatalogItemsFromFileAsync(dbContext, contentRootPath, cancellationToken).ConfigureAwait(false)
                : GetPreconfiguredCatalogItems()
                    .Select(item => new CatalogItem
                    {
                        CatalogTypeId = item.CatalogTypeId,
                        CatalogBrandId = item.CatalogBrandId,
                        AvailableStock = item.AvailableStock,
                        Description = item.Description,
                        Name = item.Name,
                        Price = item.Price,
                        PictureFileName = item.PictureFileName,
                        PictureUri = item.PictureUri,
                        RestockThreshold = item.RestockThreshold,
                        MaxStockThreshold = item.MaxStockThreshold,
                        OnReorder = item.OnReorder,
                    })
                    .ToArray();

            dbContext.ChangeTracker.Clear();

            foreach (var item in catalogItems)
            {
                item.Id = await idGenerator.GetNextIdAsync(dbContext, cancellationToken).ConfigureAwait(false);
                item.CatalogBrand = null!;
                item.CatalogType = null!;
                item.PictureUri = string.Empty;
                await dbContext.Database.ExecuteSqlRawAsync(
                    "INSERT INTO \"Catalog\" (\"Id\", \"AvailableStock\", \"CatalogBrandId\", \"CatalogTypeId\", \"Description\", \"MaxStockThreshold\", \"Name\", \"OnReorder\", \"PictureFileName\", \"Price\", \"RestockThreshold\") VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10});",
                    [item.Id, item.AvailableStock, item.CatalogBrandId, item.CatalogTypeId, item.Description, item.MaxStockThreshold, item.Name, item.OnReorder, item.PictureFileName, item.Price, item.RestockThreshold],
                    cancellationToken)
                    .ConfigureAwait(false);
            }

            dbContext.ChangeTracker.Clear();

        }

        await MaterializeCatalogPicturesAsync(contentRootPath, useCustomizationData, cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<CatalogType> GetPreconfiguredCatalogTypes()
    {
        return
        [
            new CatalogType { Type = "Mug" },
            new CatalogType { Type = "T-Shirt" },
            new CatalogType { Type = "Sheet" },
            new CatalogType { Type = "USB Memory Stick" },
        ];
    }

    private static IReadOnlyList<CatalogBrand> GetPreconfiguredCatalogBrands()
    {
        return
        [
            new CatalogBrand { Brand = "Azure" },
            new CatalogBrand { Brand = ".NET" },
            new CatalogBrand { Brand = "Visual Studio" },
            new CatalogBrand { Brand = "SQL Server" },
            new CatalogBrand { Brand = "Other" },
        ];
    }

    private static IReadOnlyList<CatalogItem> GetPreconfiguredCatalogItems()
    {
        return
        [
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 2, AvailableStock = 100, Description = ".NET Bot Black Hoodie", Name = ".NET Bot Black Hoodie", Price = 19.5M, PictureFileName = "1.png" },
            new CatalogItem { CatalogTypeId = 1, CatalogBrandId = 2, AvailableStock = 100, Description = ".NET Black & White Mug", Name = ".NET Black & White Mug", Price = 8.50M, PictureFileName = "2.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 5, AvailableStock = 100, Description = "Prism White T-Shirt", Name = "Prism White T-Shirt", Price = 12M, PictureFileName = "3.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 2, AvailableStock = 100, Description = ".NET Foundation T-shirt", Name = ".NET Foundation T-shirt", Price = 12M, PictureFileName = "4.png" },
            new CatalogItem { CatalogTypeId = 3, CatalogBrandId = 5, AvailableStock = 100, Description = "Roslyn Red Sheet", Name = "Roslyn Red Sheet", Price = 8.5M, PictureFileName = "5.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 2, AvailableStock = 100, Description = ".NET Blue Hoodie", Name = ".NET Blue Hoodie", Price = 12M, PictureFileName = "6.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 5, AvailableStock = 100, Description = "Roslyn Red T-Shirt", Name = "Roslyn Red T-Shirt", Price = 12M, PictureFileName = "7.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 5, AvailableStock = 100, Description = "Kudu Purple Hoodie", Name = "Kudu Purple Hoodie", Price = 8.5M, PictureFileName = "8.png" },
            new CatalogItem { CatalogTypeId = 1, CatalogBrandId = 5, AvailableStock = 100, Description = "Cup<T> White Mug", Name = "Cup<T> White Mug", Price = 12M, PictureFileName = "9.png" },
            new CatalogItem { CatalogTypeId = 3, CatalogBrandId = 2, AvailableStock = 100, Description = ".NET Foundation Sheet", Name = ".NET Foundation Sheet", Price = 12M, PictureFileName = "10.png" },
            new CatalogItem { CatalogTypeId = 3, CatalogBrandId = 2, AvailableStock = 100, Description = "Cup<T> Sheet", Name = "Cup<T> Sheet", Price = 8.5M, PictureFileName = "11.png" },
            new CatalogItem { CatalogTypeId = 2, CatalogBrandId = 5, AvailableStock = 100, Description = "Prism White TShirt", Name = "Prism White TShirt", Price = 12M, PictureFileName = "12.png" },
        ];
    }

    private static IEnumerable<CatalogType> GetCatalogTypesFromFile(string contentRootPath)
    {
        var csvFileCatalogTypes = Path.Combine(contentRootPath, "Setup", "CatalogTypes.csv");
        if (!File.Exists(csvFileCatalogTypes))
        {
            return GetPreconfiguredCatalogTypes();
        }

        var requiredHeaders = new[] { "catalogtype" };
        _ = GetHeaders(csvFileCatalogTypes, requiredHeaders);

        return File.ReadAllLines(csvFileCatalogTypes)
            .Skip(1)
            .Select(CreateCatalogType)
            .Where(type => type is not null)!;
    }

    private static IEnumerable<CatalogBrand> GetCatalogBrandsFromFile(string contentRootPath)
    {
        var csvFileCatalogBrands = Path.Combine(contentRootPath, "Setup", "CatalogBrands.csv");
        if (!File.Exists(csvFileCatalogBrands))
        {
            return GetPreconfiguredCatalogBrands();
        }

        var requiredHeaders = new[] { "catalogbrand" };
        _ = GetHeaders(csvFileCatalogBrands, requiredHeaders);

        return File.ReadAllLines(csvFileCatalogBrands)
            .Skip(1)
            .Select(CreateCatalogBrand)
            .Where(brand => brand is not null)!;
    }

    private static async Task<IReadOnlyList<CatalogItem>> GetCatalogItemsFromFileAsync(CatalogDbContext context, string contentRootPath, CancellationToken cancellationToken)
    {
        var csvFileCatalogItems = Path.Combine(contentRootPath, "Setup", "CatalogItems.csv");
        if (!File.Exists(csvFileCatalogItems))
        {
            return GetPreconfiguredCatalogItems();
        }

        var csvHeaders = GetHeaders(csvFileCatalogItems, RequiredCatalogItemHeaders, OptionalCatalogItemHeaders);
        var catalogTypeIdLookup = await context.CatalogTypes.ToDictionaryAsync(ct => ct.Type, ct => ct.Id, cancellationToken).ConfigureAwait(false);
        var catalogBrandIdLookup = await context.CatalogBrands.ToDictionaryAsync(cb => cb.Brand, cb => cb.Id, cancellationToken).ConfigureAwait(false);

        return File.ReadAllLines(csvFileCatalogItems)
            .Skip(1)
            .Select(row => Regex.Split(row, ",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)"))
            .Select(column => CreateCatalogItem(column, csvHeaders, catalogTypeIdLookup, catalogBrandIdLookup))
            .Where(item => item is not null)
            .Cast<CatalogItem>()
            .ToArray();
    }

    private static CatalogType CreateCatalogType(string type)
    {
        type = type.Trim('"').Trim();
        if (string.IsNullOrEmpty(type))
        {
            throw new Exception("catalog Type Name is empty");
        }

        return new CatalogType { Type = type };
    }

    private static CatalogBrand CreateCatalogBrand(string brand)
    {
        brand = brand.Trim('"').Trim();
        if (string.IsNullOrEmpty(brand))
        {
            throw new Exception("catalog Brand Name is empty");
        }

        return new CatalogBrand { Brand = brand };
    }

    private static CatalogItem CreateCatalogItem(string[] column, string[] headers, IReadOnlyDictionary<string, int> catalogTypeIdLookup, IReadOnlyDictionary<string, int> catalogBrandIdLookup)
    {
        if (column.Length != headers.Length)
        {
            throw new Exception($"column count '{column.Length}' not the same as headers count'{headers.Length}'");
        }

        var catalogTypeName = column[Array.IndexOf(headers, "catalogtypename")].Trim('"').Trim();
        if (!catalogTypeIdLookup.ContainsKey(catalogTypeName))
        {
            throw new Exception($"type={catalogTypeName} does not exist in catalogTypes");
        }

        var catalogBrandName = column[Array.IndexOf(headers, "catalogbrandname")].Trim('"').Trim();
        if (!catalogBrandIdLookup.ContainsKey(catalogBrandName))
        {
            throw new Exception($"type={catalogTypeName} does not exist in catalogTypes");
        }

        var priceString = column[Array.IndexOf(headers, "price")].Trim('"').Trim();
        if (!decimal.TryParse(priceString, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price))
        {
            throw new Exception($"price={priceString}is not a valid decimal number");
        }

        var catalogItem = new CatalogItem
        {
            CatalogTypeId = catalogTypeIdLookup[catalogTypeName],
            CatalogBrandId = catalogBrandIdLookup[catalogBrandName],
            Description = column[Array.IndexOf(headers, "description")].Trim('"').Trim(),
            Name = column[Array.IndexOf(headers, "name")].Trim('"').Trim(),
            Price = price,
            PictureFileName = column[Array.IndexOf(headers, "picturefilename")].Trim('"').Trim(),
        };

        SetOptionalInt(column, headers, "availablestock", value => catalogItem.AvailableStock = value, value => $"availableStock={value} is not a valid integer");
        SetOptionalInt(column, headers, "restockthreshold", value => catalogItem.RestockThreshold = value, value => $"restockThreshold={value} is not a valid integer");
        SetOptionalInt(column, headers, "maxstockthreshold", value => catalogItem.MaxStockThreshold = value, value => $"maxStockThreshold={value} is not a valid integer");
        SetOptionalBool(column, headers, "onreorder", value => catalogItem.OnReorder = value, value => $"onReorder={value} is not a valid boolean");

        return catalogItem;
    }

    private static string[] GetHeaders(string csvFile, string[] requiredHeaders, string[]? optionalHeaders = null)
    {
        var csvHeaders = File.ReadLines(csvFile).First().ToLowerInvariant().Split(',');
        if (csvHeaders.Length < requiredHeaders.Length)
        {
            throw new Exception($"requiredHeader count '{requiredHeaders.Length}' is bigger then csv header count '{csvHeaders.Length}' ");
        }

        if (optionalHeaders is not null && csvHeaders.Length > requiredHeaders.Length + optionalHeaders.Length)
        {
            throw new Exception($"csv header count '{csvHeaders.Length}'  is larger then required '{requiredHeaders.Length}' and optional '{optionalHeaders.Length}' headers count");
        }

        foreach (var requiredHeader in requiredHeaders)
        {
            if (!csvHeaders.Contains(requiredHeader.ToLowerInvariant()))
            {
                throw new Exception($"does not contain required header '{requiredHeader}'");
            }
        }

        return csvHeaders;
    }

    private static void SetOptionalInt(string[] column, string[] headers, string headerName, Action<int> setValue, Func<string, string> invalidMessage)
    {
        var index = Array.IndexOf(headers, headerName);
        if (index == -1)
        {
            return;
        }

        var rawValue = column[index].Trim('"').Trim();
        if (string.IsNullOrEmpty(rawValue))
        {
            return;
        }

        if (!int.TryParse(rawValue, out var parsedValue))
        {
            throw new Exception(invalidMessage(rawValue));
        }

        setValue(parsedValue);
    }

    private static void SetOptionalBool(string[] column, string[] headers, string headerName, Action<bool> setValue, Func<string, string> invalidMessage)
    {
        var index = Array.IndexOf(headers, headerName);
        if (index == -1)
        {
            return;
        }

        var rawValue = column[index].Trim('"').Trim();
        if (string.IsNullOrEmpty(rawValue))
        {
            return;
        }

        if (!bool.TryParse(rawValue, out var parsedValue))
        {
            throw new Exception(invalidMessage(rawValue));
        }

        setValue(parsedValue);
    }

    private static async Task MaterializeCatalogPicturesAsync(string contentRootPath, bool useCustomizationData, CancellationToken cancellationToken)
    {
        var picturesPath = Path.Combine(contentRootPath, "Pics");
        Directory.CreateDirectory(picturesPath);

        if (useCustomizationData)
        {
            foreach (var file in Directory.GetFiles(picturesPath))
            {
                File.Delete(file);
            }

            var zipFileCatalogItemPictures = Path.Combine(contentRootPath, "Setup", "CatalogItems.zip");
            ZipFile.ExtractToDirectory(zipFileCatalogItemPictures, picturesPath);
            return;
        }

        for (var pictureNumber = 1; pictureNumber <= 12; pictureNumber++)
        {
            var pictureFile = Path.Combine(picturesPath, $"{pictureNumber}.png");
            if (!File.Exists(pictureFile))
            {
                await File.WriteAllBytesAsync(pictureFile, MinimalPng, cancellationToken).ConfigureAwait(false);
            }
        }

        var defaultPicture = Path.Combine(picturesPath, CatalogItem.DefaultPictureName);
        if (!File.Exists(defaultPicture))
        {
            await File.WriteAllBytesAsync(defaultPicture, MinimalPng, cancellationToken).ConfigureAwait(false);
        }
    }

    private static readonly byte[] MinimalPng =
    [
        137, 80, 78, 71, 13, 10, 26, 10,
        0, 0, 0, 13, 73, 72, 68, 82,
        0, 0, 0, 1, 0, 0, 0, 1,
        8, 6, 0, 0, 0, 31, 21, 196,
        137, 0, 0, 0, 13, 73, 68, 65,
        84, 120, 156, 99, 248, 255, 255, 63,
        0, 5, 254, 2, 254, 167, 53, 129,
        132, 0, 0, 0, 0, 73, 69, 78,
        68, 174, 66, 96, 130,
    ];
}

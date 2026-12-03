using System.Globalization;
using EshopCatalog.Models;
using Microsoft.Extensions.Options;

namespace EshopCatalog.Data.Seed;

public sealed class CsvCatalogLoader
{
    private readonly CatalogSeedOptions _options;

    public CsvCatalogLoader(IOptions<CatalogSeedOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<CatalogType> LoadCatalogTypesOrDefault()
    {
        if (string.IsNullOrWhiteSpace(_options.TypesCsvPath) || !File.Exists(_options.TypesCsvPath))
        {
            return PreconfiguredData.GetPreconfiguredCatalogTypes();
        }

        var headers = GetHeaders(_options.TypesCsvPath, ["catalogtype"]);
        return File.ReadAllLines(_options.TypesCsvPath)
            .Skip(1)
            .Select(line => CreateCatalogType(line))
            .Where(item => item is not null)
            .Cast<CatalogType>()
            .ToList();
    }

    public IReadOnlyList<CatalogBrand> LoadCatalogBrandsOrDefault()
    {
        if (string.IsNullOrWhiteSpace(_options.BrandsCsvPath) || !File.Exists(_options.BrandsCsvPath))
        {
            return PreconfiguredData.GetPreconfiguredCatalogBrands();
        }

        var headers = GetHeaders(_options.BrandsCsvPath, ["catalogbrand"]);
        return File.ReadAllLines(_options.BrandsCsvPath)
            .Skip(1)
            .Select(line => CreateCatalogBrand(line))
            .Where(item => item is not null)
            .Cast<CatalogBrand>()
            .ToList();
    }

    public IReadOnlyList<CatalogItem> LoadCatalogItemsOrDefault(IReadOnlyDictionary<string, int> catalogTypeIdLookup, IReadOnlyDictionary<string, int> catalogBrandIdLookup)
    {
        if (string.IsNullOrWhiteSpace(_options.ItemsCsvPath) || !File.Exists(_options.ItemsCsvPath))
        {
            return PreconfiguredData.GetPreconfiguredCatalogItems();
        }

        var headers = GetHeaders(
            _options.ItemsCsvPath,
            ["catalogtypename", "catalogbrandname", "description", "name", "price", "picturefilename"],
            ["availablestock", "restockthreshold", "maxstockthreshold", "onreorder"]);

        return File.ReadAllLines(_options.ItemsCsvPath)
            .Skip(1)
            .Select(row => CreateCatalogItem(SplitCsvRow(row), headers, catalogTypeIdLookup, catalogBrandIdLookup))
            .ToList();
    }

    public void RefreshPicturesIfConfigured(string picturesDirectory)
    {
        if (string.IsNullOrWhiteSpace(_options.PicturesSourceDirectory) || !Directory.Exists(_options.PicturesSourceDirectory))
        {
            return;
        }

        Directory.CreateDirectory(picturesDirectory);
        foreach (var existing in Directory.GetFiles(picturesDirectory))
        {
            File.Delete(existing);
        }

        foreach (var source in Directory.GetFiles(_options.PicturesSourceDirectory))
        {
            var destination = Path.Combine(picturesDirectory, Path.GetFileName(source));
            File.Copy(source, destination, overwrite: true);
        }
    }

    public static string[] GetHeaders(string csvfile, string[] requiredHeaders, string[]? optionalHeaders = null)
    {
        var csvheaders = File.ReadLines(csvfile).First().ToLowerInvariant().Split(',');
        if (csvheaders.Length < requiredHeaders.Length)
        {
            throw new Exception($"requiredHeader count '{requiredHeaders.Length}' is bigger then csv header count '{csvheaders.Length}' ");
        }

        if (optionalHeaders is not null && csvheaders.Length > requiredHeaders.Length + optionalHeaders.Length)
        {
            throw new Exception($"csv header count '{csvheaders.Length}'  is larger then required '{requiredHeaders.Length}' and optional '{optionalHeaders.Length}' headers count");
        }

        foreach (var requiredHeader in requiredHeaders)
        {
            if (!csvheaders.Contains(requiredHeader.ToLowerInvariant()))
            {
                throw new Exception($"does not contain required header '{requiredHeader}'");
            }
        }

        return csvheaders;
    }

    public static CatalogType CreateCatalogType(string type)
    {
        type = type.Trim('"').Trim();
        if (string.IsNullOrEmpty(type))
        {
            throw new Exception("catalog Type Name is empty");
        }

        return new CatalogType { Type = type };
    }

    public static CatalogBrand CreateCatalogBrand(string brand)
    {
        brand = brand.Trim('"').Trim();
        if (string.IsNullOrEmpty(brand))
        {
            throw new Exception("catalog Brand Name is empty");
        }

        return new CatalogBrand { Brand = brand };
    }

    public static CatalogItem CreateCatalogItem(string[] column, string[] headers, IReadOnlyDictionary<string, int> catalogTypeIdLookup, IReadOnlyDictionary<string, int> catalogBrandIdLookup)
    {
        if (column.Length != headers.Length)
        {
            throw new Exception($"column count '{column.Length}' not the same as headers count'{headers.Length}'");
        }

        var catalogTypeName = ReadRequired(column, headers, "catalogtypename");
        if (!catalogTypeIdLookup.ContainsKey(catalogTypeName))
        {
            throw new Exception($"type={catalogTypeName} does not exist in catalogTypes");
        }

        var catalogBrandName = ReadRequired(column, headers, "catalogbrandname");
        if (!catalogBrandIdLookup.ContainsKey(catalogBrandName))
        {
            throw new Exception($"type={catalogTypeName} does not exist in catalogTypes");
        }

        var priceString = ReadRequired(column, headers, "price");
        if (!decimal.TryParse(priceString, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price))
        {
            throw new Exception($"price={priceString}is not a valid decimal number");
        }

        var item = new CatalogItem
        {
            CatalogTypeId = catalogTypeIdLookup[catalogTypeName],
            CatalogBrandId = catalogBrandIdLookup[catalogBrandName],
            Description = ReadRequired(column, headers, "description"),
            Name = ReadRequired(column, headers, "name"),
            Price = price,
            PictureFileName = ReadRequired(column, headers, "picturefilename")
        };

        item.AvailableStock = ParseOptionalInt(column, headers, "availablestock", value => $"availableStock={value} is not a valid integer");
        item.RestockThreshold = ParseOptionalInt(column, headers, "restockthreshold", value => $"restockThreshold={value} is not a valid integer");
        item.MaxStockThreshold = ParseOptionalInt(column, headers, "maxstockthreshold", value => $"maxStockThreshold={value} is not a valid integer");
        item.OnReorder = ParseOptionalBool(column, headers, "onreorder", value => $"onReorder={value} is not a valid boolean");

        return item;
    }

    private static string[] SplitCsvRow(string row)
    {
        return System.Text.RegularExpressions.Regex.Split(row, ",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)");
    }

    private static string ReadRequired(string[] column, string[] headers, string header)
    {
        return column[Array.IndexOf(headers, header)].Trim('"').Trim();
    }

    private static int ParseOptionalInt(string[] column, string[] headers, string header, Func<string, string> errorFactory)
    {
        var index = Array.IndexOf(headers, header);
        if (index == -1)
        {
            return 0;
        }

        var value = column[index].Trim('"').Trim();
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        if (!int.TryParse(value, out var parsed))
        {
            throw new Exception(errorFactory(value));
        }

        return parsed;
    }

    private static bool ParseOptionalBool(string[] column, string[] headers, string header, Func<string, string> errorFactory)
    {
        var index = Array.IndexOf(headers, header);
        if (index == -1)
        {
            return false;
        }

        var value = column[index].Trim('"').Trim();
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (!bool.TryParse(value, out var parsed))
        {
            throw new Exception(errorFactory(value));
        }

        return parsed;
    }
}

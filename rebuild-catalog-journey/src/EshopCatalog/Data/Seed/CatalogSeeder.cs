using EshopCatalog.Configuration;
using EshopCatalog.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EshopCatalog.Data.Seed;

public sealed class CatalogSeeder
{
    private readonly CatalogDbContext _context;
    private readonly CatalogIdGenerator _indexGenerator;
    private readonly CsvCatalogLoader _csvLoader;
    private readonly AppDataPaths _paths;

    public CatalogSeeder(
        CatalogDbContext context,
        CatalogIdGenerator indexGenerator,
        IOptions<CatalogSeedOptions> options,
        AppDataPaths paths)
    {
        _context = context;
        _indexGenerator = indexGenerator;
        _csvLoader = new CsvCatalogLoader(options);
        _paths = paths;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _context.Database.EnsureCreatedAsync(cancellationToken);

        if (await _context.CatalogItems.AnyAsync(cancellationToken))
        {
            await EnsureDefaultPictureAsync(cancellationToken);
            return;
        }

        await AddCatalogTypesAsync(cancellationToken);
        await AddCatalogBrandsAsync(cancellationToken);
        await AddCatalogItemsAsync(cancellationToken);
        _csvLoader.RefreshPicturesIfConfigured(_paths.PicturesDirectory);
        await EnsureDefaultPictureAsync(cancellationToken);
    }

    private async Task AddCatalogTypesAsync(CancellationToken cancellationToken)
    {
        var sourceTypes = _csvLoader.LoadCatalogTypesOrDefault()
            .GroupBy(x => x.Id)
            .Select(group => new CatalogType
            {
                Id = group.Key,
                Type = group.First().Type
            })
            .OrderBy(x => x.Id)
            .ToList();

        foreach (var type in sourceTypes)
        {
            _context.CatalogTypes.Add(type);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task AddCatalogBrandsAsync(CancellationToken cancellationToken)
    {
        var sourceBrands = _csvLoader.LoadCatalogBrandsOrDefault()
            .GroupBy(x => x.Id)
            .Select(group => new CatalogBrand
            {
                Id = group.Key,
                Brand = group.First().Brand
            })
            .OrderBy(x => x.Id)
            .ToList();

        foreach (var brand in sourceBrands)
        {
            _context.CatalogBrands.Add(brand);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task AddCatalogItemsAsync(CancellationToken cancellationToken)
    {
        var catalogTypeIdLookup = await _context.CatalogTypes.AsNoTracking().ToDictionaryAsync(ct => ct.Type, ct => ct.Id, cancellationToken);
        var catalogBrandIdLookup = await _context.CatalogBrands.AsNoTracking().ToDictionaryAsync(cb => cb.Brand, cb => cb.Id, cancellationToken);
        var sourceItems = _csvLoader.LoadCatalogItemsOrDefault(catalogTypeIdLookup, catalogBrandIdLookup)
            .Select(item => new CatalogItem
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                Price = item.Price,
                PictureFileName = item.PictureFileName,
                CatalogTypeId = item.CatalogTypeId,
                CatalogBrandId = item.CatalogBrandId,
                AvailableStock = item.AvailableStock,
                RestockThreshold = item.RestockThreshold,
                MaxStockThreshold = item.MaxStockThreshold,
                OnReorder = item.OnReorder
            })
            .OrderBy(item => item.Id)
            .ToList();

        foreach (var sourceItem in sourceItems)
        {
            sourceItem.CatalogBrand = null!;
            sourceItem.CatalogType = null!;
            sourceItem.PictureUri = string.Empty;
            sourceItem.PictureFileName = string.IsNullOrWhiteSpace(sourceItem.PictureFileName)
                ? CatalogItem.DefaultPictureName
                : sourceItem.PictureFileName;

            _context.CatalogItems.Add(sourceItem);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureDefaultPictureAsync(CancellationToken cancellationToken)
    {
        var picturePath = Path.Combine(_paths.PicturesDirectory, CatalogItem.DefaultPictureName);
        if (File.Exists(picturePath))
        {
            return;
        }

        await File.WriteAllBytesAsync(picturePath, CreateTransparentPng(), cancellationToken);
    }

    private static byte[] CreateTransparentPng()
    {
        return
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4,
            0x89, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x44, 0x41,
            0x54, 0x78, 0x9C, 0x63, 0x60, 0x00, 0x00, 0x00,
            0x02, 0x00, 0x01, 0xE5, 0x27, 0xD4, 0x8A, 0x00,
            0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE,
            0x42, 0x60, 0x82
        ];
    }
}

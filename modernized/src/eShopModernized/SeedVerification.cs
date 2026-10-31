using eShopModernized.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace eShopModernized.Data;

public static class SeedVerification
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            await VerifyAsync(args).ConfigureAwait(false);
            Console.WriteLine("Seed verification passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Seed verification failed: {ex}");
            return 1;
        }
    }

    private static async Task VerifyAsync(string[] args)
    {
        var rootPath = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
            ? Path.GetFullPath(args[0])
            : Path.Combine(AppContext.BaseDirectory, "seed-verification");

        if (Directory.Exists(rootPath))
        {
            Directory.Delete(rootPath, true);
        }

        Directory.CreateDirectory(rootPath);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:CatalogDbContext"] = $"Data Source={Path.Combine(rootPath, "catalog.db")}",
                ["UseCustomizationData"] = "false",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("CatalogDbContext")));
        services.AddScoped<ICatalogItemIdGenerator, CatalogItemIdGenerator>();

        var serviceProvider = services.BuildServiceProvider();
        var environment = new VerificationHostEnvironment(rootPath);

        await CatalogSeedData.SeedAsync(serviceProvider, configuration, environment).ConfigureAwait(false);
        await AssertSeedStateAsync(serviceProvider, rootPath).ConfigureAwait(false);

        await CatalogSeedData.SeedAsync(serviceProvider, configuration, environment).ConfigureAwait(false);
        await AssertIdempotentStateAsync(serviceProvider, rootPath).ConfigureAwait(false);
    }

    private static async Task AssertSeedStateAsync(ServiceProvider serviceProvider, string rootPath)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        var brandCount = await dbContext.CatalogBrands.CountAsync().ConfigureAwait(false);
        var typeCount = await dbContext.CatalogTypes.CountAsync().ConfigureAwait(false);
        var itemCount = await dbContext.CatalogItems.CountAsync().ConfigureAwait(false);

        if (brandCount != 5)
        {
            throw new InvalidOperationException($"Expected 5 catalog brands but found {brandCount}.");
        }

        if (typeCount != 4)
        {
            throw new InvalidOperationException($"Expected 4 catalog types but found {typeCount}.");
        }

        if (itemCount != 12)
        {
            throw new InvalidOperationException($"Expected 12 catalog items but found {itemCount}.");
        }

        var firstItem = await dbContext.CatalogItems.OrderBy(item => item.Id).FirstAsync().ConfigureAwait(false);
        if (firstItem.Name != ".NET Bot Black Hoodie" || firstItem.Description != ".NET Bot Black Hoodie" || firstItem.PictureFileName != "1.png")
        {
            throw new InvalidOperationException("Seeded catalog items did not preserve the expected preconfigured first item values.");
        }

        var picsPath = Path.Combine(rootPath, "Pics");
        for (var pictureNumber = 1; pictureNumber <= 12; pictureNumber++)
        {
            var picturePath = Path.Combine(picsPath, $"{pictureNumber}.png");
            if (!File.Exists(picturePath))
            {
                throw new InvalidOperationException($"Expected picture placeholder '{pictureNumber}.png' to exist.");
            }
        }

        var defaultPicture = Path.Combine(picsPath, CatalogItem.DefaultPictureName);
        if (!File.Exists(defaultPicture))
        {
            throw new InvalidOperationException($"Expected default picture '{CatalogItem.DefaultPictureName}' to exist.");
        }
    }

    private static async Task AssertIdempotentStateAsync(ServiceProvider serviceProvider, string rootPath)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        if (await dbContext.CatalogBrands.CountAsync().ConfigureAwait(false) != 5 ||
            await dbContext.CatalogTypes.CountAsync().ConfigureAwait(false) != 4 ||
            await dbContext.CatalogItems.CountAsync().ConfigureAwait(false) != 12)
        {
            throw new InvalidOperationException("Seeding was not idempotent across repeated startup execution.");
        }

        var picsPath = Path.Combine(rootPath, "Pics");
        var pictureFiles = Directory.GetFiles(picsPath, "*.png").Select(Path.GetFileName).OrderBy(name => name).ToArray();
        if (pictureFiles.Length != 13)
        {
            throw new InvalidOperationException($"Expected 13 png files after idempotent seed verification but found {pictureFiles.Length}.");
        }
    }

    private sealed class VerificationHostEnvironment(string rootPath) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = nameof(SeedVerification);
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = rootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(rootPath);
    }
}

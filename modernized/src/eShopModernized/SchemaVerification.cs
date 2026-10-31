using eShopModernized.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Data;

public static class SchemaVerification
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            await VerifyAsync(args).ConfigureAwait(false);
            Console.WriteLine("Schema verification passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Schema verification failed: {ex.Message}");
            return 1;
        }
    }

    private static async Task VerifyAsync(string[] args)
    {
        var databasePath = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
            ? args[0]
            : Path.Combine(AppContext.BaseDirectory, "schema-verification.db");

        if (File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
        }.ToString();

        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlite(connectionString)
            .Options;

        await using var dbContext = new CatalogDbContext(options);
        await dbContext.Database.EnsureCreatedAsync().ConfigureAwait(false);

        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var connection = new SqliteConnection(connectionString))
        {
            await connection.OpenAsync().ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";

            await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                tables.Add(reader.GetString(0));
            }
        }

        string[] requiredTables = ["Catalog", "CatalogBrand", "CatalogType"];
        foreach (var requiredTable in requiredTables)
        {
            if (!tables.Contains(requiredTable))
            {
                throw new InvalidOperationException($"Required table '{requiredTable}' was not created.");
            }
        }

        if (new CatalogItem().PictureFileName != CatalogItem.DefaultPictureName)
        {
            throw new InvalidOperationException("CatalogItem default picture filename did not match the source contract.");
        }

        var paginated = new PaginatedItemsViewModel<CatalogItem>(2, 5, 11, []);
        if (paginated.ActualPage != 2 || paginated.ItemsPerPage != 5 || paginated.TotalItems != 11 || paginated.TotalPages != 3)
        {
            throw new InvalidOperationException("PaginatedItemsViewModel paging metadata did not match the source constructor behavior.");
        }
    }
}

using System.Net;
using EshopCatalog.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EshopCatalog.Tests;

public class CatalogFoundationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CatalogFoundationTests(WebApplicationFactory<Program> factory)
    {
        var dataRoot = Path.Combine(Path.GetTempPath(), "eshop-catalog-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataRoot);

        Environment.SetEnvironmentVariable("APP_DATA_DIR", dataRoot);
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task Health_returns_ok_payload()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", content);
        Assert.Contains("\"catalogItems\":12", content);
    }

    [Fact]
    public async Task Catalog_pages_and_api_return_seeded_data()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var home = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        var homeBody = await home.Content.ReadAsStringAsync();
        Assert.Contains("Catalog manager", homeBody);
        Assert.Contains("Showing 10 of 12 products - Page 1 - 2", homeBody);
        Assert.Contains(".NET Bot Black Hoodie", homeBody);

        var details = await client.GetAsync("/Catalog/Details/1");
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        var detailsBody = await details.Content.ReadAsStringAsync();
        Assert.Contains("Details", detailsBody);
        Assert.Contains(".NET Bot Black Hoodie", detailsBody);

        var apiItem = await client.GetAsync("/api/catalog/1");
        Assert.Equal(HttpStatusCode.OK, apiItem.StatusCode);
        var apiBody = await apiItem.Content.ReadAsStringAsync();
        Assert.Contains("\"id\":1", apiBody);
        Assert.Contains("\"name\":\".NET Bot Black Hoodie\"", apiBody);
    }

    [Fact]
    public async Task Missing_details_routes_return_not_found()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Catalog/Details/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/catalog/9999")).StatusCode);
    }

    [Fact]
    public async Task Seeder_populates_database_with_expected_rows()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        Assert.Equal(12, await db.CatalogItems.CountAsync());
        Assert.Equal(5, await db.CatalogBrands.CountAsync());
        Assert.Equal(4, await db.CatalogTypes.CountAsync());
    }
}

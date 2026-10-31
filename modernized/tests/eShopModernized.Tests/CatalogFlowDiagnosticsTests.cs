using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class CatalogFlowDiagnosticsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CatalogFlowDiagnosticsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Catalog_Index_ContainsSeededRowsAndActionLinks()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Catalog");

        Assert.Contains("Blue Mug", html);
        Assert.Contains("Black T-Shirt", html);
        Assert.Contains("Contoso", html);
        Assert.Contains("Fabrikam", html);
        Assert.Contains("Mug", html);
        Assert.Contains("T-Shirt", html);
        Assert.Contains("/Catalog/Details/1", html);
        Assert.Contains("/Catalog/Edit/1", html);
        Assert.Contains("/Catalog/Delete/1", html);
        Assert.Contains("/Catalog/Details/2", html);
        Assert.Contains("/Catalog/Edit/2", html);
        Assert.Contains("/Catalog/Delete/2", html);
    }

    [Fact]
    public async Task Catalog_Details_ForSeededItem_RendersPictureRoute()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/Catalog/Details?id=1");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Mug", html);
        Assert.Contains("/items/1/pic", html);
    }
}

using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class RouteDebugTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RouteDebugTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Debug_Catalog_Item_Ids_Shows_Seeded_State()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/__debug/catalog-items");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"id\":1", body);
        Assert.Contains("\"exists\":true", body);
    }

    [Fact]
    public async Task Debug_Pic_Probe_Shows_Item_And_Filename()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/__debug/pic/1");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("dummy.png", body);
    }
}

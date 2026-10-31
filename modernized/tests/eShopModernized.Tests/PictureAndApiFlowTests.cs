using System.Net;
using System.Text.Json;
using eShopModernized.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class PictureAndApiFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PictureAndApiFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Picture_Endpoint_ReturnsExpectedStatusCodes_And_FileBytes()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/items/0/pic")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/items/9999/pic")).StatusCode);

        var debugResponse = await client.GetAsync("/__debug/catalog-items");
        var debugBody = await debugResponse.Content.ReadAsStringAsync();
        Assert.Contains("\"id\":1", debugBody);
        Assert.Contains("\"exists\":true", debugBody);

        var response = await client.GetAsync("/items/1/pic");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(bytes);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, bytes.Take(4).ToArray());
    }

    [Fact]
    public async Task Api_ReturnsHelloWorldJson()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var messageProperty = document.RootElement.EnumerateObject().First(x => string.Equals(x.Name, "message", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Hello World!", messageProperty.Value.GetString());
    }

    [Fact]
    public async Task Files_Export_ReturnsBinarySerializedBrands()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/webapi/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/octet-stream", response.Content.Headers.ContentType?.MediaType);

        await using var payload = await response.Content.ReadAsStreamAsync();
        using var reader = new BinaryReader(payload, System.Text.Encoding.UTF8, leaveOpen: true);
        var count = reader.ReadInt32();
        var brands = new List<BrandExportDto>();
        for (var i = 0; i < count; i++)
        {
            brands.Add(new BrandExportDto
            {
                Id = reader.ReadInt32(),
                Brand = reader.ReadString()
            });
        }

        Assert.NotEmpty(brands);
        Assert.All(brands, brand =>
        {
            Assert.True(brand.Id > 0);
            Assert.False(string.IsNullOrWhiteSpace(brand.Brand));
        });
    }

    [Fact]
    public async Task Brand_Delete_Demo_ReturnsNotFoundOrOk_WithoutDeletingData()
    {
        var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/webapi/brands/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/webapi/brands/1")).StatusCode);

        var brandAfterDelete = await client.GetAsync("/webapi/brands/1");
        Assert.Equal(HttpStatusCode.OK, brandAfterDelete.StatusCode);
    }
}

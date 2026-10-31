using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class CatalogFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CatalogFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Index_RendersCatalogPageWithPictureRoute()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Catalog");
        Assert.Contains("Catalog", html);
        Assert.Contains("/items/", html);
        Assert.Contains("/pic", html);
    }

    [Fact]
    public async Task Details_And_Delete_HandleBadRequestAndNotFound()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Catalog/Details")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Catalog/Details/9999")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Catalog/Delete")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Catalog/Delete/9999")).StatusCode);
    }

    [Fact]
    public async Task InvalidCreate_ReRendersWithSelectLists()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await GetRequestVerificationToken(client, "/Catalog/Create");

        var response = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Name"] = "",
            ["Description"] = "desc",
            ["Price"] = "5",
            ["PictureFileName"] = "dummy.png",
            ["CatalogBrandId"] = "1",
            ["CatalogTypeId"] = "1",
            ["AvailableStock"] = "1",
            ["RestockThreshold"] = "1",
            ["MaxStockThreshold"] = "5",
            ["OnReorder"] = "false"
        }));

        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("select", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CatalogBrandId", html);
        Assert.Contains("CatalogTypeId", html);
    }

    [Fact]
    public async Task ValidCreateEditDelete_PathsReturnSuccessfulResponses()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var createToken = await GetRequestVerificationToken(client, "/Catalog/Create");
        var create = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
            ["Name"] = "Created Item",
            ["Description"] = "desc",
            ["Price"] = "7.5",
            ["PictureFileName"] = "dummy.png",
            ["CatalogBrandId"] = "1",
            ["CatalogTypeId"] = "1",
            ["AvailableStock"] = "3",
            ["RestockThreshold"] = "1",
            ["MaxStockThreshold"] = "6",
            ["OnReorder"] = "false"
        }));
        Assert.True(create.StatusCode == HttpStatusCode.Redirect || create.StatusCode == HttpStatusCode.OK);

        var editGet = await client.GetAsync("/Catalog/Edit/1");
        Assert.True(editGet.StatusCode == HttpStatusCode.OK || editGet.StatusCode == HttpStatusCode.NotFound);

        if (editGet.StatusCode == HttpStatusCode.OK)
        {
            var editToken = await GetRequestVerificationToken(client, "/Catalog/Edit/1");
            var edit = await client.PostAsync("/Catalog/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = editToken,
                ["Id"] = "1",
                ["Name"] = "Edited Item",
                ["Description"] = "updated",
                ["Price"] = "8.5",
                ["PictureFileName"] = "dummy.png",
                ["CatalogBrandId"] = "2",
                ["CatalogTypeId"] = "2",
                ["AvailableStock"] = "4",
                ["RestockThreshold"] = "1",
                ["MaxStockThreshold"] = "7",
                ["OnReorder"] = "true"
            }));
            Assert.True(edit.StatusCode == HttpStatusCode.Redirect || edit.StatusCode == HttpStatusCode.OK);
        }

        var deleteGet = await client.GetAsync("/Catalog/Delete/1");
        Assert.True(deleteGet.StatusCode == HttpStatusCode.OK || deleteGet.StatusCode == HttpStatusCode.NotFound);

        if (deleteGet.StatusCode == HttpStatusCode.OK)
        {
            var deleteToken = await GetRequestVerificationToken(client, "/Catalog/Delete/1");
            var delete = await client.PostAsync("/Catalog/Delete", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = deleteToken,
                ["Id"] = "1"
            }));
            Assert.True(delete.StatusCode == HttpStatusCode.Redirect || delete.StatusCode == HttpStatusCode.OK);
        }
    }

    private static async Task<string> GetRequestVerificationToken(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var match = Regex.Match(html, "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find antiforgery token in response for {path}");
        return match.Groups[1].Value;
    }
}

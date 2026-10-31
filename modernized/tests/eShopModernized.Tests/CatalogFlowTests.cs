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
    public async Task ValidCreateEditDelete_FlowPersistsAndRedirectsToIndex()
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
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        Assert.True(IsCatalogIndexRedirect(create.Headers.Location), $"Expected redirect to catalog index but got '{create.Headers.Location}'.");

        var indexAfterCreate = await client.GetStringAsync("/Catalog");
        Assert.Contains("Created Item", indexAfterCreate);

        var createdId = ExtractItemId(indexAfterCreate, "Created Item");

        var editToken = await GetRequestVerificationToken(client, $"/Catalog/Edit/{createdId}");
        var edit = await client.PostAsync("/Catalog/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = editToken,
            ["Id"] = createdId.ToString(),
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
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        Assert.True(IsCatalogIndexRedirect(edit.Headers.Location), $"Expected redirect to catalog index but got '{edit.Headers.Location}'.");

        var detailsHtml = await client.GetStringAsync($"/Catalog/Details/{createdId}");
        Assert.Contains("Edited Item", detailsHtml);
        Assert.Contains("Fabrikam", detailsHtml);
        Assert.Contains("T-Shirt", detailsHtml);

        var deleteToken = await GetRequestVerificationToken(client, $"/Catalog/Delete/{createdId}");
        var delete = await client.PostAsync("/Catalog/Delete", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = deleteToken,
            ["Id"] = createdId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        Assert.True(IsCatalogIndexRedirect(delete.Headers.Location), $"Expected redirect to catalog index but got '{delete.Headers.Location}'.");

        var deletedDetails = await client.GetAsync($"/Catalog/Details/{createdId}");
        Assert.Equal(HttpStatusCode.NotFound, deletedDetails.StatusCode);
    }

    private static int ExtractItemId(string html, string itemName)
    {
        var rowPattern = $@"<tr>.*?<td>{Regex.Escape(itemName)}</td>.*?<a href=""/Catalog/Edit/(?<id>\d+)"">Edit</a>";
        var match = Regex.Match(html, rowPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        Assert.True(match.Success, $"Could not find item id for '{itemName}' in catalog index. HTML:\n{html}");
        return int.Parse(match.Groups["id"].Value);
    }

    private static bool IsCatalogIndexRedirect(Uri? location)
    {
        var redirect = location?.OriginalString ?? location?.ToString();
        return redirect is "/" or "/Catalog" or "/Catalog/Index";
    }

    private static async Task<string> GetRequestVerificationToken(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var match = Regex.Match(html, "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find antiforgery token in response for {path}");
        return match.Groups[1].Value;
    }
}

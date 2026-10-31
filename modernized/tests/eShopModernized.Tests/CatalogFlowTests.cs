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
        Assert.Contains("http://localhost/items/1/pic", html);
        Assert.Contains("http://localhost/items/2/pic", html);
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
        Assert.Contains("<option selected=\"selected\" value=\"1\">Contoso</option>", html);
        Assert.Contains("<option selected=\"selected\" value=\"1\">Mug</option>", html);
    }

    [Fact]
    public async Task InvalidEdit_ReRendersWithSelectLists()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await GetRequestVerificationToken(client, "/Catalog/Edit/1");

        var response = await client.PostAsync("/Catalog/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Id"] = "1",
            ["Name"] = "",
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

        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("CatalogBrandId", html);
        Assert.Contains("CatalogTypeId", html);
        Assert.Contains("<option selected=\"selected\" value=\"2\">Fabrikam</option>", html);
        Assert.Contains("<option selected=\"selected\" value=\"2\">T-Shirt</option>", html);
    }

    [Fact]
    public async Task ValidCreateEditDelete_PersistsAndRedirects()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var createToken = await GetRequestVerificationToken(client, "/Catalog/Create");
        var create = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
            ["Id"] = "0",
            ["Name"] = "Created Item",
            ["Description"] = "desc",
            ["Price"] = "7.5",
            ["PictureFileName"] = "dummy.png",
            ["CatalogBrandId"] = "1",
            ["CatalogTypeId"] = "1",
            ["AvailableStock"] = "3",
            ["RestockThreshold"] = "1",
            ["MaxStockThreshold"] = "6",
            ["OnReorder"] = "false",
            ["__Invariant"] = "AvailableStock",
            ["__Invariant"] = "RestockThreshold",
            ["__Invariant"] = "MaxStockThreshold"
        }));
        var createBody = await create.Content.ReadAsStringAsync();
        Assert.True(
            create.StatusCode == HttpStatusCode.Redirect || create.StatusCode == HttpStatusCode.Found,
            $"Expected redirect after create but got {(int)create.StatusCode} {create.StatusCode}. Body: {createBody}");
        Assert.Equal("/", create.Headers.Location?.OriginalString);

        var afterCreateHtml = await client.GetStringAsync("/Catalog");
        Assert.Contains("Created Item", afterCreateHtml);

        var createdId = ExtractCatalogItemId(afterCreateHtml, "Created Item");

        var details = await client.GetAsync($"/Catalog/Details/{createdId}");
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        var detailsHtml = await details.Content.ReadAsStringAsync();
        Assert.Contains("Created Item", detailsHtml);
        Assert.Contains($"http://localhost/items/{createdId}/pic", detailsHtml);

        var editGet = await client.GetAsync($"/Catalog/Edit/{createdId}");
        Assert.Equal(HttpStatusCode.OK, editGet.StatusCode);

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
            ["OnReorder"] = "true",
            ["__Invariant"] = "AvailableStock",
            ["__Invariant"] = "RestockThreshold",
            ["__Invariant"] = "MaxStockThreshold"
        }));
        Assert.True(
            edit.StatusCode == HttpStatusCode.Redirect || edit.StatusCode == HttpStatusCode.Found,
            $"Expected redirect after edit but got {(int)edit.StatusCode} {edit.StatusCode}");
        Assert.Equal("/", edit.Headers.Location?.OriginalString);

        var afterEditHtml = await client.GetStringAsync("/Catalog");
        Assert.Contains("Edited Item", afterEditHtml);
        Assert.DoesNotContain("Created Item", afterEditHtml);

        var deleteGet = await client.GetAsync($"/Catalog/Delete/{createdId}");
        Assert.Equal(HttpStatusCode.OK, deleteGet.StatusCode);

        var deleteToken = await GetRequestVerificationToken(client, $"/Catalog/Delete/{createdId}");
        var delete = await client.PostAsync("/Catalog/Delete", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = deleteToken,
            ["Id"] = createdId.ToString()
        }));
        Assert.True(
            delete.StatusCode == HttpStatusCode.Redirect || delete.StatusCode == HttpStatusCode.Found,
            $"Expected redirect after delete but got {(int)delete.StatusCode} {delete.StatusCode}");
        Assert.Equal("/Catalog", delete.Headers.Location?.OriginalString);

        var afterDeleteHtml = await client.GetStringAsync("/Catalog");
        Assert.DoesNotContain("Edited Item", afterDeleteHtml);
        Assert.DoesNotContain($"/Catalog/Details/{createdId}", afterDeleteHtml);
    }

    private static int ExtractCatalogItemId(string html, string itemName)
    {
        var escapedName = Regex.Escape(itemName);
        var match = Regex.Match(
            html,
            $"/Catalog/Details/(?<id>\\d+)[\\s\\S]*?{escapedName}",
            RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"Could not find catalog item id for {itemName}");
        return int.Parse(match.Groups["id"].Value);
    }

    private static async Task<string> GetRequestVerificationToken(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var match = Regex.Match(html, "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find antiforgery token in response for {path}");
        return match.Groups[1].Value;
    }
}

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
    public async Task Index_RendersSeededCatalogPageWithBrandTypeAndPictureRoutes()
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync("/Catalog");

        Assert.Contains("Catalog", html);
        Assert.Contains("<table", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/items/", html);
        Assert.Contains("/pic", html);
        Assert.Contains("Details", html);
        Assert.Contains("Edit", html);
        Assert.Contains("Delete", html);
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
    public async Task InvalidCreate_And_InvalidEdit_ReRenderWithSelectLists()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var createPageHtml = await client.GetStringAsync("/Catalog");

        var createToken = await GetRequestVerificationToken(client, "/Catalog/Create");
        var createResponse = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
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

        var createHtml = await createResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        Assert.Contains("<select", createHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("name=\"CatalogBrandId\"", createHtml);
        Assert.Contains("name=\"CatalogTypeId\"", createHtml);
        Assert.Contains("Contoso", createHtml);
        Assert.Contains("Mug", createHtml);

        var editCandidate = ExtractAllActionIds(createPageHtml, "Edit").First();
        var editGet = await client.GetAsync($"/Catalog/Edit?id={editCandidate}");
        Assert.Equal(HttpStatusCode.OK, editGet.StatusCode);

        var editToken = await GetRequestVerificationToken(client, $"/Catalog/Edit?id={editCandidate}");
        var editResponse = await client.PostAsync("/Catalog/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = editToken,
            ["Id"] = editCandidate.ToString(),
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

        var editHtml = await editResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, editResponse.StatusCode);
        Assert.Contains("<select", editHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("name=\"CatalogBrandId\"", editHtml);
        Assert.Contains("name=\"CatalogTypeId\"", editHtml);
        Assert.Contains("Fabrikam", editHtml);
        Assert.Contains("T-Shirt", editHtml);
    }

    [Fact]
    public async Task ValidCreateEditDelete_FlowPersistsAndRedirectsToIndex()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = true });

        var createPageHtml = await client.GetStringAsync("/Catalog");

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

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var createdItemId = 3;
        var detailsAfterCreate = await client.GetAsync($"/Catalog/Details?id={createdItemId}");
        Assert.Equal(HttpStatusCode.OK, detailsAfterCreate.StatusCode);
        var createdDetailsHtml = await detailsAfterCreate.Content.ReadAsStringAsync();
        Assert.Contains("Created Item", createdDetailsHtml);

        var editGet = await client.GetAsync($"/Catalog/Edit?id={createdItemId}");
        Assert.Equal(HttpStatusCode.OK, editGet.StatusCode);

        var editToken = await GetRequestVerificationToken(client, $"/Catalog/Edit?id={createdItemId}");
        var edit = await client.PostAsync("/Catalog/Edit", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = editToken,
            ["Id"] = createdItemId.ToString(),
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

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var afterEdit = await client.GetStringAsync("/Catalog");
        Assert.Contains("Edited Item", afterEdit);
        Assert.Contains("Fabrikam", afterEdit);
        Assert.Contains("T-Shirt", afterEdit);
        Assert.DoesNotContain("Created Item", afterEdit);

        var detailsResponse = await client.GetAsync($"/Catalog/Details?id={createdItemId}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var details = await detailsResponse.Content.ReadAsStringAsync();
        Assert.Contains("Edited Item", details);

        var deleteGet = await client.GetAsync($"/Catalog/Delete?id={createdItemId}");
        Assert.Equal(HttpStatusCode.OK, deleteGet.StatusCode);

        var deleteToken = await GetRequestVerificationToken(client, $"/Catalog/Delete?id={createdItemId}");
        var delete = await client.PostAsync("/Catalog/Delete", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = deleteToken,
            ["Id"] = createdItemId.ToString()
        }));

        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        var afterDelete = await client.GetStringAsync("/Catalog");
        Assert.DoesNotContain("Edited Item", afterDelete);
        Assert.DoesNotContain($"/Catalog/Edit/{createdItemId}", afterDelete);
        Assert.DoesNotContain($"/Catalog/Delete/{createdItemId}", afterDelete);
    }

    private static IEnumerable<int> ExtractAllActionIds(string html, string action)
    {
        var pattern = $"/Catalog/{action}/(?<id>\\d+)";
        return Regex.Matches(html, pattern)
            .Select(match => int.Parse(match.Groups["id"].Value))
            .Distinct()
            .ToList();
    }

    private static int ExtractFirstActionId(string html, string action, ISet<int> excludedIds)
    {
        var id = ExtractAllActionIds(html, action).FirstOrDefault(candidate => !excludedIds.Contains(candidate));
        Assert.True(id > 0, $"Could not find new {action} link.");
        return id;
    }

    private static int ExtractActionId(string html, string action, string itemName)
    {
        var rowPattern = $"<tr>\\s*<td>{Regex.Escape(itemName)}</td>.*?<a href=\"/Catalog/{action}/(?<id>\\d+)\">{action}</a>";
        var match = Regex.Match(html, rowPattern, RegexOptions.Singleline);
        Assert.True(match.Success, $"Could not find {action} link for item '{itemName}'.");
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

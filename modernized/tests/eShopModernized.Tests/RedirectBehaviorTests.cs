using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class RedirectBehaviorTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RedirectBehaviorTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_Post_Redirects_To_Catalog_Index_Path_And_Persists_Name_On_Index()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await CatalogFlowTestHelpers.GetRequestVerificationToken(client, "/Catalog/Create");

        var response = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Name"] = "Redirect Check Item",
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

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Catalog", response.Headers.Location?.OriginalString);

        var afterCreateHtml = await client.GetStringAsync("/Catalog");
        Assert.Contains("Redirect Check Item", afterCreateHtml);

        var createdId = ExtractCatalogItemId(afterCreateHtml, "Redirect Check Item");
        var detailsHtml = await client.GetStringAsync($"/Catalog/Details/{createdId}");
        Assert.Contains($"/Catalog/Edit/{createdId}", detailsHtml);
        Assert.Contains($"Name:", detailsHtml);
        Assert.Contains("Blue Mug", detailsHtml);
        Assert.DoesNotContain("Redirect Check Item", detailsHtml);
    }

    private static int ExtractCatalogItemId(string html, string itemName)
    {
        var escapedName = System.Text.RegularExpressions.Regex.Escape(itemName);
        var match = System.Text.RegularExpressions.Regex.Match(
            html,
            $"/Catalog/Details/(?<id>\\d+)[\\s\\S]*?{escapedName}",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"Could not find catalog item id for {itemName}");
        return int.Parse(match.Groups["id"].Value);
    }
}

internal static class CatalogFlowTestHelpers
{
    public static async Task<string> GetRequestVerificationToken(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var match = System.Text.RegularExpressions.Regex.Match(html, "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find antiforgery token in response for {path}");
        return match.Groups[1].Value;
    }
}

using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eShopModernized.Tests;

public class CatalogCreateResponseDiagnosticsTests : IClassFixture<CatalogFlowDebugFactory>
{
    private readonly CatalogFlowDebugFactory _factory;

    public CatalogCreateResponseDiagnosticsTests(CatalogFlowDebugFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ValidCreate_ResponseBody_IsCapturedForDiagnosis()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var token = await GetRequestVerificationToken(client, "/Catalog/Create");

        var response = await client.PostAsync("/Catalog/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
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

        var body = await response.Content.ReadAsStringAsync();
        var validationSummary = Regex.Match(body, "<div class=\"validation-summary-errors\"[^>]*>(.*?)</div>", RegexOptions.Singleline);
        throw new Xunit.Sdk.XunitException($"Status={(int)response.StatusCode} {response.StatusCode}\nSummaryMatch={validationSummary.Success}\nSummary={validationSummary.Groups[1].Value}\nBody:\n{body}");
    }

    private static async Task<string> GetRequestVerificationToken(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(path);
        var match = Regex.Match(html, "<input name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"Could not find antiforgery token in response for {path}");
        return match.Groups[1].Value;
    }
}

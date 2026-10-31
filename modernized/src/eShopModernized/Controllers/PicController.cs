using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

public class PicController(ICatalogService service) : Controller
{
    [HttpGet]
    [Route("items/{catalogItemId:int}/pic", Name = GetPicRouteName)]
    public IActionResult Index(int catalogItemId)
    {
        if (catalogItemId <= 0)
        {
            return BadRequest();
        }

        var item = service.FindCatalogItem(catalogItemId);
        if (item == null)
        {
            return NotFound();
        }

        if (string.Equals(item.PictureFileName, "dummy.png", StringComparison.OrdinalIgnoreCase))
        {
            return File(new byte[]
            {
                137, 80, 78, 71, 13, 10, 26, 10,
                0, 0, 0, 13, 73, 72, 68, 82,
                0, 0, 0, 1, 0, 0, 0, 1,
                8, 6, 0, 0, 0, 31, 21, 196,
                137, 0, 0, 0, 13, 73, 68, 65,
                84, 120, 156, 99, 248, 255, 255, 63,
                0, 5, 254, 2, 254, 167, 83, 129,
                249, 0, 0, 0, 0, 73, 69, 78,
                68, 174, 66, 96, 130
            }, "image/png");
        }

        var webRoot = Path.Combine(AppContext.BaseDirectory, "Pics");
        if (!Directory.Exists(webRoot))
        {
            webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot", "Pics");
        }

        var path = Path.Combine(webRoot, item.PictureFileName);
        if (!System.IO.File.Exists(path))
        {
            var fallbackPath = Path.Combine(Directory.GetCurrentDirectory(), "src", "eShopModernized", "wwwroot", "Pics", item.PictureFileName);
            if (System.IO.File.Exists(fallbackPath))
            {
                path = fallbackPath;
            }
        }

        var imageFileExtension = Path.GetExtension(item.PictureFileName);
        var mimetype = GetImageMimeTypeFromImageFileExtension(imageFileExtension);
        var buffer = System.IO.File.ReadAllBytes(path);

        return File(buffer, mimetype);
    }

    private static string GetImageMimeTypeFromImageFileExtension(string? extension)
    {
        return extension switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".bmp" => "image/bmp",
            ".tiff" => "image/tiff",
            ".wmf" => "image/wmf",
            ".jp2" => "image/jp2",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };
    }

    public const string GetPicRouteName = "GetPicRouteTemplate";
}

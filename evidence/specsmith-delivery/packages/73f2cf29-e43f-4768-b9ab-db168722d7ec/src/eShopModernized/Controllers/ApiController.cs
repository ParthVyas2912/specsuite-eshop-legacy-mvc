using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

[Route("api")]
public class ApiController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return Json(new { Message = "Hello World!" });
    }
}

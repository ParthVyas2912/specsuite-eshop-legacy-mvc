using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EshopCatalog.Configuration;

public static class DataDirectoryResolver
{
    public static string Resolve(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = Environment.GetEnvironmentVariable("DATA_DIR")
            ?? Environment.GetEnvironmentVariable("COBRA_DATA_DIR")
            ?? Environment.GetEnvironmentVariable("APP_DATA_DIR")
            ?? configuration["AppDataDirectory"];

        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = Path.Combine(environment.ContentRootPath, "data");
        }

        return Path.GetFullPath(configured);
    }
}

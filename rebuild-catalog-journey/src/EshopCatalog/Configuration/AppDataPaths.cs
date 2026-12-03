namespace EshopCatalog.Configuration;

public sealed class AppDataPaths
{
    public AppDataPaths(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        PicturesDirectory = Path.Combine(dataDirectory, "pictures");
    }

    public string DataDirectory { get; }

    public string PicturesDirectory { get; }
}

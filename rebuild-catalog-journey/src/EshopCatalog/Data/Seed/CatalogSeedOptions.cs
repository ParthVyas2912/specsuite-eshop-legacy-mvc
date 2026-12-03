namespace EshopCatalog.Data.Seed;

public class CatalogSeedOptions
{
    public const string SectionName = "CatalogSeed";

    public string? TypesCsvPath { get; set; }

    public string? BrandsCsvPath { get; set; }

    public string? ItemsCsvPath { get; set; }

    public string? PicturesSourceDirectory { get; set; }
}

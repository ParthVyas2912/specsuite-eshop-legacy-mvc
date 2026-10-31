using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace eShopModernized.Models;

public class CatalogItem
{
    public const string DefaultPictureName = "dummy.png";

    public CatalogItem()
    {
        PictureFileName = DefaultPictureName;
    }

    public int Id { get; set; }

    [Required(AllowEmptyStrings = false)]
    [MinLength(1)]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    [Required]
    public string PictureFileName { get; set; } = DefaultPictureName;

    [NotMapped]
    public string PictureUri { get; set; } = string.Empty;

    public int CatalogTypeId { get; set; }
    public CatalogType CatalogType { get; set; } = null!;

    public int CatalogBrandId { get; set; }
    public CatalogBrand CatalogBrand { get; set; } = null!;

    public int AvailableStock { get; set; }
    public int RestockThreshold { get; set; }
    public int MaxStockThreshold { get; set; }
    public bool OnReorder { get; set; }
}

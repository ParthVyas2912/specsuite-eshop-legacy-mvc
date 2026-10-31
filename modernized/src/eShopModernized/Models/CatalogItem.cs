using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Text.Json.Serialization;

namespace eShopModernized.Models;

public class CatalogItem
{
    public const string DefaultPictureName = "dummy.png";

    public CatalogItem()
    {
        PictureFileName = DefaultPictureName;
    }

    public int Id { get; set; }

    [Required]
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

    [NotMapped]
    [JsonIgnore]
    [ValidateNever]
    public CatalogType CatalogType { get; set; } = null!;

    public int CatalogBrandId { get; set; }

    [NotMapped]
    [JsonIgnore]
    [ValidateNever]
    public CatalogBrand CatalogBrand { get; set; } = null!;

    public int AvailableStock { get; set; }
    public int RestockThreshold { get; set; }
    public int MaxStockThreshold { get; set; }
    public bool OnReorder { get; set; }
}

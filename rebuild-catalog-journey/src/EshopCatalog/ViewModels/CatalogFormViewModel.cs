using System.ComponentModel.DataAnnotations;
using EshopCatalog.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EshopCatalog.ViewModels;

public class CatalogFormViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999")]
    public decimal Price { get; set; }

    public string PictureFileName { get; set; } = CatalogItem.DefaultPictureName;

    [Range(1, int.MaxValue)]
    public int CatalogTypeId { get; set; }

    [Range(1, int.MaxValue)]
    public int CatalogBrandId { get; set; }

    public int AvailableStock { get; set; }

    public int RestockThreshold { get; set; }

    public int MaxStockThreshold { get; set; }

    public bool OnReorder { get; set; }

    public string PictureUri { get; set; } = string.Empty;

    public IReadOnlyList<SelectListItem> BrandOptions { get; set; } = [];

    public IReadOnlyList<SelectListItem> TypeOptions { get; set; } = [];

    public CatalogItem ToCatalogItem()
    {
        return new CatalogItem
        {
            Id = Id ?? 0,
            Name = Name,
            Description = Description,
            Price = Price,
            PictureFileName = PictureFileName,
            CatalogTypeId = CatalogTypeId,
            CatalogBrandId = CatalogBrandId,
            AvailableStock = AvailableStock,
            RestockThreshold = RestockThreshold,
            MaxStockThreshold = MaxStockThreshold,
            OnReorder = OnReorder,
            PictureUri = PictureUri
        };
    }

    public static CatalogFormViewModel FromCatalogItem(CatalogItem item)
    {
        return new CatalogFormViewModel
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            Price = item.Price,
            PictureFileName = item.PictureFileName,
            CatalogTypeId = item.CatalogTypeId,
            CatalogBrandId = item.CatalogBrandId,
            AvailableStock = item.AvailableStock,
            RestockThreshold = item.RestockThreshold,
            MaxStockThreshold = item.MaxStockThreshold,
            OnReorder = item.OnReorder,
            PictureUri = item.PictureUri
        };
    }
}

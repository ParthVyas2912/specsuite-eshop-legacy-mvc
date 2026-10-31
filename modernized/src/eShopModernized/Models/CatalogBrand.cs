using System.ComponentModel.DataAnnotations;

namespace eShopModernized.Models;

public class CatalogBrand
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Brand { get; set; } = string.Empty;
}

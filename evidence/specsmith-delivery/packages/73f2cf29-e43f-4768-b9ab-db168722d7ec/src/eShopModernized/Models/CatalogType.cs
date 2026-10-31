using System.ComponentModel.DataAnnotations;

namespace eShopModernized.Models;

public class CatalogType
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Type { get; set; } = string.Empty;
}

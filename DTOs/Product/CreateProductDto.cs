using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.DTOs.Product;

public class CreateProductDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(32)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MinLength(20)]
    public string Description { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PriceAfterDiscount { get; set; }

    public List<string> Images { get; set; } = new();

    [Required]
    public string ImageCover { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue)]
    public int BrandId { get; set; }
}

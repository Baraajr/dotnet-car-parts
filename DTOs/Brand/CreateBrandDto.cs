using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.DTOs.Brand;

public class CreateBrandDto
{
    [Required]
    [MinLength(2)]
    [MaxLength(32)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public required IFormFile Image { get; set; }
}

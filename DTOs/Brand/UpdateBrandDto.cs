using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.DTOs.Brand;

public class UpdateBrandDto
{
    [MinLength(2)]
    [MaxLength(32)]
    public string? Name { get; set; }

    public IFormFile? Image { get; set; }
}

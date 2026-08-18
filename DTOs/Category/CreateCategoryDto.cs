using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.DTOs.Category;

public class CreateCategoryDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(32)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public required IFormFile Image { get; set; }
}

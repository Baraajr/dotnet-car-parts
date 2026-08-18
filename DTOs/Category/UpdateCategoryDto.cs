using System.ComponentModel.DataAnnotations;

namespace CarParts.Api.DTOs.Category;

public class UpdateCategoryDto
{
    [MinLength(3)]
    [MaxLength(32)]
    public string? Name { get; set; }

    public IFormFile? Image { get; set; }
}

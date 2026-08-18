namespace CarParts.Api.Models;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public int Sold { get; set; } = 0;

    public decimal Price { get; set; }

    public decimal? PriceAfterDiscount { get; set; }

    public List<string> Images { get; set; } = new();

    public string ImageCover { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;

    public decimal? RatingsAverage { get; set; }

    public int RatingsQuantity { get; set; } = 0;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

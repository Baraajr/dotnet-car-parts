using CarParts.Api.Data;
using CarParts.Api.DTOs.Product;
using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarParts.Api.Services;

public class ProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Product> CreateAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Slug = dto.Name
                .ToLower()
                .Replace(" ", "-"),

            Description = dto.Description,
            Quantity = dto.Quantity,
            Price = dto.Price,
            PriceAfterDiscount = dto.PriceAfterDiscount,
            Images = dto.Images,
            ImageCover = dto.ImageCover,
            // CategoryId = dto.CategoryId,
            // BrandId = dto.BrandId
        };

        _context.Products.Add(product);

        await _context.SaveChangesAsync();

        return product;
    }
}
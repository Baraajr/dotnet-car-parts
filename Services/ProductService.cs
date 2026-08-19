using CarParts.Api.Data;
using CarParts.Api.DTOs.Product;
using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarParts.Api.Services;

public class ProductService
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductService(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products.AsNoTracking().ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Product> CreateAsync(CreateProductDto dto)
    {
        var brandExists = await _context.Brands.AnyAsync(b => b.Id == dto.BrandId);

        if (!brandExists)
            throw new KeyNotFoundException($"Brand with id {dto.BrandId} not found.");

        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);

        if (!categoryExists)
            throw new KeyNotFoundException($"Category with id {dto.CategoryId} not found.");

        var imagePaths = new List<string>();

        foreach (var image in dto.Images)
        {
            var imagePath = await SaveImageAsync(image);
            imagePaths.Add(imagePath);
        }

        var imageCoverPath = await SaveImageAsync(dto.ImageCover);

        var product = new Product
        {
            Name = dto.Name,
            Slug = dto.Name.ToLower().Replace(" ", "-"),
            Description = dto.Description,
            Quantity = dto.Quantity,
            Price = dto.Price,
            PriceAfterDiscount = dto.PriceAfterDiscount,
            Images = imagePaths,
            ImageCover = imageCoverPath,
            CategoryId = dto.CategoryId,
            BrandId = dto.BrandId,
        };

        _context.Products.Add(product);

        await _context.SaveChangesAsync();

        return product;
    }

    public async Task<Product?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return null;

        if (dto.BrandId.HasValue)
        {
            var brandExists = await _context.Brands.AnyAsync(b => b.Id == dto.BrandId.Value);

            if (!brandExists)
                throw new KeyNotFoundException($"Brand with id {dto.BrandId.Value} not found.");

            product.BrandId = dto.BrandId.Value;
        }

        if (dto.CategoryId.HasValue)
        {
            var categoryExists = await _context.Categories.AnyAsync(c =>
                c.Id == dto.CategoryId.Value
            );

            if (!categoryExists)
                throw new KeyNotFoundException(
                    $"Category with id {dto.CategoryId.Value} not found."
                );

            product.CategoryId = dto.CategoryId.Value;
        }

        // Update normal properties only if provided
        if (dto.Name != null)
            product.Name = dto.Name;

        if (dto.Description != null)
            product.Description = dto.Description;

        if (dto.Quantity.HasValue)
            product.Quantity = dto.Quantity.Value;

        if (dto.Price.HasValue)
            product.Price = dto.Price.Value;

        if (dto.PriceAfterDiscount.HasValue)
            product.PriceAfterDiscount = dto.PriceAfterDiscount.Value;

        // Replace gallery images if provided
        if (dto.Images != null && dto.Images.Count > 0)
        {
            var imagePaths = new List<string>();

            foreach (var image in dto.Images)
            {
                var imagePath = await SaveImageAsync(image);
                imagePaths.Add(imagePath);
            }

            product.Images = imagePaths;
        }

        // Replace cover image if provided
        if (dto.ImageCover != null)
        {
            product.ImageCover = await SaveImageAsync(dto.ImageCover);
        }

        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return product;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return false;

        _context.Products.Remove(product);

        await _context.SaveChangesAsync();

        return true;
    }

    private async Task<string> SaveImageAsync(IFormFile image)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";

        var folderPath = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "images",
            "products"
        );

        Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);

        await image.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }

    public async Task<List<Product>> SearchAsync(string text)
    {
        return await _context
            .Products.Where(p =>
                EF.Functions.ILike(p.Name, $"%{text}%")
                || EF.Functions.ILike(p.Description, $"%{text}%")
            )
            .ToListAsync();
    }
}

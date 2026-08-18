using CarParts.Api.Data;
using CarParts.Api.DTOs.Brand;
using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarParts.Api.Services;

public class BrandService
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public BrandService(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<List<Brand>> GetAllAsync()
    {
        return await _context.Brands.AsNoTracking().ToListAsync();
    }

    public async Task<Brand?> GetByIdAsync(int id)
    {
        return await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<Brand> CreateAsync(CreateBrandDto dto)
    {
        var imageUrl = await SaveImageAsync(dto.Image);

        var brand = new Brand
        {
            Name = dto.Name,
            Slug = dto.Name.ToLower().Replace(" ", "-"),
            Image = imageUrl,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        _context.Brands.Add(brand);

        await _context.SaveChangesAsync();

        return brand;
    }

    public async Task<Brand?> UpdateAsync(int id, UpdateBrandDto dto)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id);

        if (brand == null)
            return null;

        if (dto.Name != null)
        {
            brand.Name = dto.Name;
            brand.Slug = dto.Name.ToLower().Replace(" ", "-");
        }

        if (dto.Image != null)
        {
            DeleteImage(brand.Image);

            brand.Image = await SaveImageAsync(dto.Image);
        }

        brand.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return brand;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id);

        if (brand == null)
            return false;

        DeleteImage(brand.Image);

        _context.Brands.Remove(brand);

        await _context.SaveChangesAsync();

        return true;
    }

    private async Task<string> SaveImageAsync(IFormFile image)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";

        var folderPath = Path.Combine(_environment.ContentRootPath, "wwwroot", "images", "brands");

        Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);

        await image.CopyToAsync(stream);

        return $"/images/brands/{fileName}";
    }

    private void DeleteImage(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl))
            return;

        var fileName = Path.GetFileName(imageUrl);

        var filePath = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "images",
            "brands",
            fileName
        );

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }
}

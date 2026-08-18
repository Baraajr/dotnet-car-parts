using CarParts.Api.Data;
using CarParts.Api.DTOs.Category;
using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarParts.Api.Services;

public class CategoryService
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public CategoryService(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _context.Categories.AsNoTracking().ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Category> CreateAsync(CreateCategoryDto dto)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.Image.FileName)}";

        var folderPath = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "images",
            "categories"
        );

        Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, fileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await dto.Image.CopyToAsync(stream);
        }

        var imageUrl = $"/images/categories/{fileName}";

        var category = new Category
        {
            Name = dto.Name,
            Slug = dto.Name.ToLower().Replace(" ", "-"),
            Image = imageUrl,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        _context.Categories.Add(category);

        await _context.SaveChangesAsync();

        return category;
    }

    public async Task<Category?> UpdateAsync(int id, UpdateCategoryDto dto)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
            return null;

        if (dto.Name != null)
        {
            category.Name = dto.Name;
            category.Slug = dto.Name.ToLower().Replace(" ", "-");
        }

        if (dto.Image != null)
        {
            // Delete old image
            // DeleteImage(category.Image);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.Image.FileName)}";

            var folderPath = Path.Combine(
                _environment.ContentRootPath,
                "wwwroot",
                "images",
                "categories"
            );

            Directory.CreateDirectory(folderPath);

            var filePath = Path.Combine(folderPath, fileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.Image.CopyToAsync(stream);
            }

            category.Image = $"/images/categories/{fileName}";
        }

        category.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return category;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
            return false;

        // DeleteImage(category.Image);

        _context.Categories.Remove(category);

        await _context.SaveChangesAsync();

        return true;
    }

    // private void DeleteImage(string? imageUrl)
    // {
    //     if (string.IsNullOrEmpty(imageUrl))
    //         return;

    //     var fileName = Path.GetFileName(imageUrl);

    //     var filePath = Path.Combine(
    //         _environment.ContentRootPath,
    //         "wwwroot",
    //         "images",
    //         "categories",
    //         fileName
    //     );

    //     if (File.Exists(filePath))
    //     {
    //         File.Delete(filePath);
    //     }
    // }
}

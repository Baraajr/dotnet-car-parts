using System.Net;
using System.Net.Http.Headers;
using CarParts.Api.Data;
using CarParts.Api.Models;
using CarParts.Api.Tests.infraStructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarParts.Api.Tests.integration;

public class CategoryControllerTests : IntegrationTestBase
{
    public CategoryControllerTests(TestWebApplicationFactory factory)
        : base(factory) { }

    // ============================================================
    // GET ALL
    // ============================================================

    [Fact]
    public async Task GetAll_ShouldReturn200AndCategories()
    {
        var categoryId = await SeedCategory("BMW");

        var response = await SendAsync(HttpMethod.Get, "/api/v1/categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("BMW", body);

        await DeleteSeedCategory(categoryId);
    }

    // ============================================================
    // GET BY ID
    // ============================================================

    [Fact]
    public async Task GetById_WhenCategoryExists_ShouldReturn200AndCorrectCategory()
    {
        var categoryId = await SeedCategory("Mercedes");

        var response = await SendAsync(HttpMethod.Get, $"/api/v1/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Mercedes", body);
        Assert.Contains("mercedes", body);

        await DeleteSeedCategory(categoryId);
    }

    [Fact]
    public async Task GetById_WhenCategoryDoesNotExist_ShouldReturn404()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/categories/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ============================================================
    // CREATE
    // ============================================================

    [Fact]
    public async Task Create_AsAdmin_ShouldReturn201()
    {
        using var form = CreateCategoryForm(name: "BMW", imageName: "bmw.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("BMW", body);
        Assert.Contains("bmw", body);

        var createdCategory = await FindCategory("BMW");

        Assert.NotNull(createdCategory);

        await DeleteCategoryAndImage(createdCategory!.Id);
    }

    [Fact]
    public async Task Create_ShouldGenerateSlug()
    {
        using var form = CreateCategoryForm(name: "Land Rover", imageName: "land-rover.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var category = await FindCategory("Land Rover");

        Assert.NotNull(category);
        Assert.Equal("land-rover", category!.Slug);

        await DeleteCategoryAndImage(category.Id);
    }

    [Fact]
    public async Task Create_ShouldSaveImage()
    {
        using var form = CreateCategoryForm(name: "Audi", imageName: "audi.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var category = await FindCategory("Audi");

        Assert.NotNull(category);
        Assert.False(string.IsNullOrEmpty(category!.Image));

        var imagePath = GetImagePath(category.Image);

        Assert.True(File.Exists(imagePath));

        await DeleteCategoryAndImage(category.Id);
    }

    [Fact]
    public async Task Create_WhenNameIsMissing_ShouldReturn400()
    {
        using var form = CreateCategoryForm(name: null, imageName: "bmw.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenImageIsMissing_ShouldReturn400()
    {
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("BMW"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenNameIsTooShort_ShouldReturn400()
    {
        using var form = CreateCategoryForm(name: "A", imageName: "a.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenNameIsTooLong_ShouldReturn400()
    {
        var longName = new string('A', 33);

        using var form = CreateCategoryForm(name: longName, imageName: "category.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ============================================================
    // UPDATE
    // ============================================================

    [Fact]
    public async Task Update_NameOnly_ShouldUpdateNameAndSlug()
    {
        var categoryId = await SeedCategory("Old Category");

        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("New Category"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/categories/{categoryId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var category = await FindCategory(categoryId);

        Assert.NotNull(category);
        Assert.Equal("New Category", category!.Name);
        Assert.Equal("new-category", category.Slug);

        await DeleteCategoryAndImage(categoryId);
    }

    [Fact]
    public async Task Update_ImageOnly_ShouldReplaceImage()
    {
        var categoryId = await SeedCategory("BMW", "/images/categories/old-image.jpg");

        var oldImagePath = GetImagePath("/images/categories/old-image.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(oldImagePath)!);

        await File.WriteAllBytesAsync(oldImagePath, new byte[] { 1, 2, 3 });

        using var form = CreateCategoryForm(name: null, imageName: "new-image.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/categories/{categoryId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var category = await FindCategory(categoryId);

        Assert.NotNull(category);
        Assert.Contains("/images/categories/", category!.Image);

        var newImagePath = GetImagePath(category.Image);

        Assert.True(File.Exists(newImagePath));

        await DeleteCategoryAndImage(categoryId);
    }

    [Fact]
    public async Task Update_NameAndImage_ShouldUpdateBoth()
    {
        var categoryId = await SeedCategory("BMW", "/images/categories/old-image.jpg");

        var oldImagePath = GetImagePath("/images/categories/old-image.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(oldImagePath)!);

        await File.WriteAllBytesAsync(oldImagePath, new byte[] { 1, 2, 3 });

        using var form = CreateCategoryForm(name: "BMW Motors", imageName: "new-image.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/categories/{categoryId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var category = await FindCategory(categoryId);

        Assert.NotNull(category);
        Assert.Equal("BMW Motors", category!.Name);
        Assert.Equal("bmw-motors", category.Slug);

        var newImagePath = GetImagePath(category.Image);

        Assert.True(File.Exists(newImagePath));

        await DeleteCategoryAndImage(categoryId);
    }

    [Fact]
    public async Task Update_WhenCategoryDoesNotExist_ShouldReturn404()
    {
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("Mercedes"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            "/api/v1/categories/999999",
            form
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithInvalidName_ShouldReturn400()
    {
        var categoryId = await SeedCategory("BMW");

        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("A"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/categories/{categoryId}",
            form
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await DeleteSeedCategory(categoryId);
    }

    // ============================================================
    // DELETE
    // ============================================================

    [Fact]
    public async Task Delete_WhenCategoryExists_ShouldReturn204()
    {
        var categoryId = await SeedCategory("Toyota", "/images/categories/toyota.jpg");

        var imagePath = GetImagePath("/images/categories/toyota.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);

        await File.WriteAllBytesAsync(imagePath, new byte[] { 1, 2, 3 });

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Delete,
            $"/api/v1/categories/{categoryId}"
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var category = await FindCategory(categoryId);

        Assert.Null(category);
    }

    [Fact]
    public async Task Delete_WhenCategoryDoesNotExist_ShouldReturn404()
    {
        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Delete, "/api/v1/categories/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ============================================================
    // AUTHORIZATION
    // ============================================================

    [Fact]
    public async Task GetAll_WhenUserIsAdmin_ShouldReturn200()
    {
        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Get, "/api/v1/categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenUserIsNotAdmin_ShouldReturn403()
    {
        using var form = CreateCategoryForm("BMW", "bmw.jpg");
        var user = await SeedUser();

        var response = await SendAsUser(user, HttpMethod.Post, "/api/v1/categories", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenUserIsNotAdmin_ShouldReturn403()
    {
        var categoryId = await SeedCategory("BMW");

        var user = await SeedUser();

        var response = await SendAsUser(
            user,
            HttpMethod.Delete,
            $"/api/v1/categories/{categoryId}"
        );

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        await DeleteSeedCategory(categoryId);
    }

    private static MultipartFormDataContent CreateCategoryForm(string? name, string imageName)
    {
        var form = new MultipartFormDataContent();

        if (name != null)
        {
            form.Add(new StringContent(name), "Name");
        }

        var image = new ByteArrayContent(
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 }
        );

        image.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        form.Add(image, "Image", imageName);

        return form;
    }

    private async Task<int> SeedCategory(string name, string image = "/images/categories/test.jpg")
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var category = new Category
        {
            Name = name,
            Slug = name.ToLower().Replace(" ", "-"),
            Image = image,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        context.Categories.Add(category);

        await context.SaveChangesAsync();

        return category.Id;
    }

    private async Task<Category?> FindCategory(string name)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context.Categories.AsNoTracking().FirstOrDefaultAsync(b => b.Name == name);
    }

    private async Task<Category?> FindCategory(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context.Categories.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    private async Task DeleteSeedCategory(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var category = await context.Categories.FindAsync(id);

        if (category != null)
        {
            context.Categories.Remove(category);
            await context.SaveChangesAsync();
        }
    }

    private async Task DeleteCategoryAndImage(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var category = await context.Categories.FindAsync(id);

        if (category == null)
            return;

        if (!string.IsNullOrEmpty(category.Image))
        {
            var imagePath = GetImagePath(category.Image);

            if (File.Exists(imagePath))
                File.Delete(imagePath);
        }

        context.Categories.Remove(category);

        await context.SaveChangesAsync();
    }

    private string GetImagePath(string? imageUrl)
    {
        var fileName = Path.GetFileName(imageUrl);

        Assert.False(string.IsNullOrEmpty(fileName));

        return Path.Combine(
            _factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath,
            "wwwroot",
            "images",
            "categories",
            fileName
        );
    }
}

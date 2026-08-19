using System.Net;
using System.Net.Http.Headers;
using CarParts.Api.Data;
using CarParts.Api.Models;
using CarParts.Api.Tests.infraStructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarParts.Api.Tests.integration;

public class BrandsControllerTests : IntegrationTestBase
{
    public BrandsControllerTests(TestWebApplicationFactory factory)
        : base(factory) { }

    // ============================================================
    // GET ALL
    // ============================================================

    [Fact]
    public async Task GetAll_ShouldReturn200AndBrands()
    {
        var brandId = await SeedBrand("BMW");

        var response = await SendAsync(HttpMethod.Get, "/api/v1/brands");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("BMW", body);

        await DeleteSeedBrand(brandId);
    }

    // ============================================================
    // GET BY ID
    // ============================================================

    [Fact]
    public async Task GetById_WhenBrandExists_ShouldReturn200AndCorrectBrand()
    {
        var brandId = await SeedBrand("Mercedes");

        var response = await SendAsync(HttpMethod.Get, $"/api/v1/brands/{brandId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Mercedes", body);
        Assert.Contains("mercedes", body);

        await DeleteSeedBrand(brandId);
    }

    [Fact]
    public async Task GetById_WhenBrandDoesNotExist_ShouldReturn404()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/v1/brands/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ============================================================
    // CREATE
    // ============================================================

    [Fact]
    public async Task Create_AsAdmin_ShouldReturn201()
    {
        using var form = CreateBrandForm(name: "BMW", imageName: "bmw.jpg");
        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("BMW", body);
        Assert.Contains("bmw", body);

        var createdBrand = await FindBrand("BMW");

        Assert.NotNull(createdBrand);

        await DeleteBrandAndImage(createdBrand!.Id);
    }

    [Fact]
    public async Task Create_ShouldGenerateSlug()
    {
        using var form = CreateBrandForm(name: "Land Rover", imageName: "land-rover.jpg");

        var admin = await SeedUser(role: UserRole.Admin);

        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var brand = await FindBrand("Land Rover");

        Assert.NotNull(brand);
        Assert.Equal("land-rover", brand!.Slug);

        await DeleteBrandAndImage(brand.Id);
    }

    [Fact]
    public async Task Create_ShouldSaveImage()
    {
        using var form = CreateBrandForm(name: "Audi", imageName: "audi.jpg");
        var admin = await SeedUser(role: UserRole.Admin);

        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var brand = await FindBrand("Audi");

        Assert.NotNull(brand);
        Assert.False(string.IsNullOrEmpty(brand!.Image));

        var imagePath = GetImagePath(brand.Image);

        Assert.True(File.Exists(imagePath));

        await DeleteBrandAndImage(brand.Id);
    }

    [Fact]
    public async Task Create_WhenNameIsMissing_ShouldReturn400()
    {
        using var form = CreateBrandForm(name: null, imageName: "bmw.jpg");

        var admin = await SeedUser(role: UserRole.Admin);

        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenImageIsMissing_ShouldReturn400()
    {
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("BMW"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenNameIsTooShort_ShouldReturn400()
    {
        using var form = CreateBrandForm(name: "A", imageName: "a.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenNameIsTooLong_ShouldReturn400()
    {
        var longName = new string('A', 33);

        using var form = CreateBrandForm(name: longName, imageName: "brand.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ============================================================
    // UPDATE
    // ============================================================

    [Fact]
    public async Task Update_NameOnly_ShouldUpdateNameAndSlug()
    {
        var brandId = await SeedBrand("Old Brand");

        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("New Brand"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/brands/{brandId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var brand = await FindBrand(brandId);

        Assert.NotNull(brand);
        Assert.Equal("New Brand", brand!.Name);
        Assert.Equal("new-brand", brand.Slug);

        await DeleteBrandAndImage(brandId);
    }

    [Fact]
    public async Task Update_ImageOnly_ShouldReplaceImage()
    {
        var brandId = await SeedBrand("BMW", "/images/brands/old-image.jpg");

        var oldImagePath = GetImagePath("/images/brands/old-image.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(oldImagePath)!);

        await File.WriteAllBytesAsync(oldImagePath, new byte[] { 1, 2, 3 });

        using var form = CreateBrandForm(name: null, imageName: "new-image.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/brands/{brandId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var brand = await FindBrand(brandId);

        Assert.NotNull(brand);
        Assert.Contains("/images/brands/", brand!.Image);

        var newImagePath = GetImagePath(brand.Image);

        Assert.True(File.Exists(newImagePath));

        await DeleteBrandAndImage(brandId);
    }

    [Fact]
    public async Task Update_NameAndImage_ShouldUpdateBoth()
    {
        var brandId = await SeedBrand("BMW", "/images/brands/old-image.jpg");

        var oldImagePath = GetImagePath("/images/brands/old-image.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(oldImagePath)!);

        await File.WriteAllBytesAsync(oldImagePath, new byte[] { 1, 2, 3 });

        using var form = CreateBrandForm(name: "BMW Motors", imageName: "new-image.jpg");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/brands/{brandId}",
            form
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var brand = await FindBrand(brandId);

        Assert.NotNull(brand);
        Assert.Equal("BMW Motors", brand!.Name);
        Assert.Equal("bmw-motors", brand.Slug);

        var newImagePath = GetImagePath(brand.Image);

        Assert.True(File.Exists(newImagePath));

        await DeleteBrandAndImage(brandId);
    }

    [Fact]
    public async Task Update_WhenBrandDoesNotExist_ShouldReturn404()
    {
        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("Mercedes"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Patch, "/api/v1/brands/999999", form);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_WithInvalidName_ShouldReturn400()
    {
        var brandId = await SeedBrand("BMW");

        using var form = new MultipartFormDataContent();

        form.Add(new StringContent("A"), "Name");

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(
            admin,
            HttpMethod.Patch,
            $"/api/v1/brands/{brandId}",
            form
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await DeleteSeedBrand(brandId);
    }

    // ============================================================
    // DELETE
    // ============================================================

    [Fact]
    public async Task Delete_WhenBrandExists_ShouldReturn204()
    {
        var brandId = await SeedBrand("Toyota", "/images/brands/toyota.jpg");

        var imagePath = GetImagePath("/images/brands/toyota.jpg");

        Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);

        await File.WriteAllBytesAsync(imagePath, new byte[] { 1, 2, 3 });

        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Delete, $"/api/v1/brands/{brandId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var brand = await FindBrand(brandId);

        Assert.Null(brand);
    }

    [Fact]
    public async Task Delete_WhenBrandDoesNotExist_ShouldReturn404()
    {
        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Delete, "/api/v1/brands/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ============================================================
    // AUTHORIZATION
    // ============================================================

    [Fact]
    public async Task GetAll_WhenUserIsAdmin_ShouldReturn200()
    {
        var admin = await SeedUser(role: UserRole.Admin);
        var response = await SendAsAdmin(admin, HttpMethod.Get, "/api/v1/brands");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenUserIsNotAdmin_ShouldReturn403()
    {
        using var form = CreateBrandForm("BMW", "bmw.jpg");

        var user = await SeedUser();
        var response = await SendAsUser(user, HttpMethod.Post, "/api/v1/brands", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenUserIsNotAdmin_ShouldReturn403()
    {
        var brandId = await SeedBrand("BMW");
        var user = await SeedUser();

        var response = await SendAsUser(user, HttpMethod.Delete, $"/api/v1/brands/{brandId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        await DeleteSeedBrand(brandId);
    }

    private static MultipartFormDataContent CreateBrandForm(string? name, string imageName)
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

    private async Task<int> SeedBrand(string name, string image = "/images/brands/test.jpg")
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var brand = new Brand
        {
            Name = name,
            Slug = name.ToLower().Replace(" ", "-"),
            Image = image,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        context.Brands.Add(brand);

        await context.SaveChangesAsync();

        return brand.Id;
    }

    private async Task<Brand?> FindBrand(string name)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Name == name);
    }

    private async Task<Brand?> FindBrand(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    private async Task DeleteSeedBrand(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var brand = await context.Brands.FindAsync(id);

        if (brand != null)
        {
            context.Brands.Remove(brand);
            await context.SaveChangesAsync();
        }
    }

    private async Task DeleteBrandAndImage(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var brand = await context.Brands.FindAsync(id);

        if (brand == null)
            return;

        if (!string.IsNullOrEmpty(brand.Image))
        {
            var imagePath = GetImagePath(brand.Image);

            if (File.Exists(imagePath))
                File.Delete(imagePath);
        }

        context.Brands.Remove(brand);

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
            "brands",
            fileName
        );
    }
}

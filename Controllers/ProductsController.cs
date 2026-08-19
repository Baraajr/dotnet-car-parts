using System.Text.Json;
using CarParts.Api.DTOs.Product;
using CarParts.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarParts.Api.Controllers;

[ApiController]
[Route("api/v1/products")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _productService;

    public ProductsController(ProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _productService.GetAllAsync();

        return Ok(new { status = "success", data = products });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);

        if (product is null)
            return NotFound();

        return Ok(product);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateProductDto dto)
    {
        var product = await _productService.CreateAsync(dto);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        foreach (var property in dto.GetType().GetProperties())
        {
            Console.WriteLine($"request body dto {property.Name}: {property.GetValue(dto)}");
        }
        var product = await _productService.UpdateAsync(id, dto);

        if (product == null)
            return NotFound();

        return Ok(product);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _productService.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] JsonElement body)
    {
        var text = body.GetProperty("text").GetString();

        if (string.IsNullOrWhiteSpace(text))
        {
            return BadRequest(new { status = "fail", message = "Search text is required." });
        }

        var products = await _productService.SearchAsync(text);

        return Ok(new { products });
    }
}

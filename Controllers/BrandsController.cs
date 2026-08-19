using CarParts.Api.DTOs.Brand;
using CarParts.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarParts.Api.Controllers;

[ApiController]
[Route("api/v1/brands")]
public class BrandsController : ControllerBase
{
    private readonly BrandService _brandService;

    public BrandsController(BrandService brandService)
    {
        _brandService = brandService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var brands = await _brandService.GetAllAsync();

        return Ok(new { status = "success", data = brands });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var brand = await _brandService.GetByIdAsync(id);

        if (brand is null)
            return NotFound(new { status = "fail", message = "Brand not found" });

        return Ok(new { status = "success", data = brand });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromForm] CreateBrandDto dto)
    {
        var brand = await _brandService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = brand.Id },
            new { status = "success", data = brand }
        );
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromForm] UpdateBrandDto dto)
    {
        var brand = await _brandService.UpdateAsync(id, dto);

        if (brand is null)
            return NotFound(new { status = "fail", message = "Brand not found" });

        return Ok(new { status = "success", data = brand });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _brandService.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { status = "fail", message = "Brand not found" });

        return NoContent();
    }
}

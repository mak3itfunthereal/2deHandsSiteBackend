using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Eindproject.DTOs;
using Eindproject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll([FromQuery] ProductFilterQuery filter)
    {
        var products = await productService.GetAllAsync(filter, GetUserId());
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await productService.GetByIdAsync(id, GetUserId());
        if (product is null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ProductDto>> Create([FromBody] ProductDto request)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var (product, error) = await productService.CreateAsync(request, userId.Value);
        if (error is not null || product is null)
        {
            return BadRequest(new { message = error ?? "Unable to create listing." });
        }

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] ProductDto request)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var (product, statusCode, error) = await productService.UpdateAsync(id, request, userId.Value);
        if (statusCode == StatusCodes.Status404NotFound)
        {
            return NotFound(new { message = error });
        }
        if (statusCode == StatusCodes.Status403Forbidden)
        {
            return Forbid();
        }
        if (product is null)
        {
            return BadRequest(new { message = error ?? "Unable to update listing." });
        }

        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult> Delete(int id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var (deleted, statusCode) = await productService.DeleteAsync(id, userId.Value);
        if (statusCode == StatusCodes.Status404NotFound)
        {
            return NotFound();
        }
        if (statusCode == StatusCodes.Status403Forbidden)
        {
            return Forbid();
        }

        return Ok(new { success = deleted });
    }

    private int? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(value, out var id) ? id : null;
    }
}

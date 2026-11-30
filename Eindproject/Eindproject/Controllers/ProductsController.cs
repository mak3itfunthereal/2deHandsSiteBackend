using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Eindproject.DTOs;
using Eindproject.Services;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> Get(
        [FromQuery] string? q,
        [FromQuery] string? category,
        [FromQuery] string? city,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? state,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var products = await productService.GetProductsAsync(
            q,
            category,
            city,
            minPrice,
            maxPrice,
            state,
            status,
            cancellationToken);
        return Ok(products);
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await productService.GetCategoriesAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await productService.GetProductByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(
        [FromBody] ProductDto input,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await productService.CreateProductAsync(
                input,
                TryGetCurrentUserId(),
                cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ImageValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(
        int id,
        [FromBody] ProductDto input,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await productService.UpdateProductAsync(id, input, cancellationToken);
            if (updated is null)
            {
                return NotFound(new { error = $"Product with ID {id} not found." });
            }

            return Ok(updated);
        }
        catch (ImageValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var removed = await productService.DeleteProductAsync(id, cancellationToken);
        return Ok(new { success = removed });
    }

    [HttpPost("{id:int}/bids")]
    public async Task<ActionResult<BidDto>> AddBid(
        int id,
        [FromBody] CreateBidRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Bid amount must be greater than zero." });
        }

        var bid = await productService.AddBidAsync(id, request.Amount, TryGetCurrentUserId(), cancellationToken);
        if (bid is null)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(bid);
    }

    private int? TryGetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(userIdValue, out var userId) ? userId : null;
    }
}

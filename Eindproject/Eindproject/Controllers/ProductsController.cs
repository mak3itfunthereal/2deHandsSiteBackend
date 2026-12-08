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
        [FromQuery] string? sort,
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
            sort,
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
        catch (Exception ex) when (ex is ImageValidationException or ArgumentException)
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
        catch (Exception ex) when (ex is ImageValidationException or ArgumentException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/sold")]
    public async Task<ActionResult<ProductDto>> MarkAsSold(int id, CancellationToken cancellationToken)
    {
        var updated = await productService.MarkAsSoldAsync(id, cancellationToken);
        if (updated is null)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(updated);
    }

    [HttpPatch("{id:int}/boost")]
    public async Task<ActionResult<ProductDto>> SetBoost(
        int id,
        [FromBody] UpdateProductBoostRequestDto? request,
        CancellationToken cancellationToken)
    {
        var updated = await productService.SetBoostStatusAsync(id, request?.Boosted ?? true, cancellationToken);
        if (updated is null)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(updated);
    }

    [HttpPatch("{id:int}/auction")]
    public async Task<ActionResult<ProductDto>> SetAuction(
        int id,
        [FromBody] UpdateAuctionRequestDto? request,
        CancellationToken cancellationToken)
    {
        var updated = await productService.SetAuctionEndAtAsync(
            id,
            request?.AuctionEndAt,
            request?.DurationHours,
            cancellationToken);
        if (updated is null)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ProductDto>> UpdateStatus(
        int id,
        [FromBody] UpdateProductStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await productService.UpdateStatusAsync(id, request.Status, cancellationToken);
            if (updated is null)
            {
                return NotFound(new { error = $"Product with ID {id} not found." });
            }

            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/soft-delete")]
    public async Task<IActionResult> SoftDelete(int id, CancellationToken cancellationToken)
    {
        var removed = await productService.SoftDeleteProductAsync(id, cancellationToken);
        if (!removed)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(new { success = true, softDeleted = true, status = "archived" });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        [FromQuery] bool permanent = false,
        CancellationToken cancellationToken = default)
    {
        var removed = await productService.DeleteProductAsync(id, permanent, cancellationToken);
        if (!removed)
        {
            return NotFound(new { error = $"Product with ID {id} not found." });
        }

        return Ok(new
        {
            success = true,
            softDeleted = !permanent,
            status = permanent ? "deleted" : "archived"
        });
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

        try
        {
            var bid = await productService.AddBidAsync(
                id,
                request.Amount,
                TryGetCurrentUserId(),
                cancellationToken,
                request.MaxAmount);
            if (bid is null)
            {
                return NotFound(new { error = $"Product with ID {id} not found." });
            }

            return Ok(bid);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private int? TryGetCurrentUserId()
    {
        var userIdValue = User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(userIdValue, out var userId) ? userId : null;
    }
}

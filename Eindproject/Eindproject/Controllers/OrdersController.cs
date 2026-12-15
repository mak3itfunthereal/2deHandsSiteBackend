using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequestDto request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var buyerId))
        {
            return Unauthorized();
        }

        var result = await orderService.CreateAsync(buyerId, request.ListingId);

        return result.Status switch
        {
            OrderCreateStatus.Created => StatusCode(StatusCodes.Status201Created, result.Order),
            OrderCreateStatus.ListingNotFound => NotFound(new
            {
                message = "This listing does not exist."
            }),
            OrderCreateStatus.CannotBuyOwnListing => StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "You cannot purchase your own listing."
            }),
            _ => Conflict(new
            {
                message = "This listing is no longer available."
            })
        };
    }
}

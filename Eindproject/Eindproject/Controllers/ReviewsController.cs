using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController(IReviewService reviewService) : ControllerBase
{
    [HttpGet("sellers/{sellerId:int}")]
    public async Task<ActionResult<SellerReviewsDto>> GetSellerReviews(int sellerId)
    {
        return Ok(await reviewService.GetSellerReviewsAsync(sellerId));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewRequestDto request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var result = await reviewService.SubmitAsync(userId, request);

        return result.Status switch
        {
            ReviewSubmitStatus.Created => CreatedAtAction(
                nameof(GetSellerReviews),
                new { sellerId = result.Review!.SellerId },
                result.Review),
            ReviewSubmitStatus.OrderNotFound => NotFound(new
            {
                message = "That order does not exist."
            }),
            ReviewSubmitStatus.NotBuyer => StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "Only the buyer of this order can review the seller."
            }),
            ReviewSubmitStatus.CannotReviewYourself => BadRequest(new
            {
                message = "You cannot review yourself."
            }),
            ReviewSubmitStatus.OrderCancelled => Conflict(new
            {
                message = "Cancelled orders cannot be reviewed."
            }),
            _ => Conflict(new
            {
                message = "You have already reviewed this order."
            })
        };
    }
}

using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/reports")]
public class ListingReportsController(IListingReportService reportService) : ControllerBase
{
    [Authorize(Roles = "admin")]
    [HttpGet]
    public async Task<ActionResult<List<ListingReportDto>>> GetAll()
    {
        return Ok(await reportService.GetAllAsync());
    }

    [Authorize(Roles = "admin")]
    [HttpPost("{reportId:int}/review")]
    public async Task<ActionResult<object>> MarkReviewed(
        int reportId,
        ReviewListingReportRequestDto request)
    {
        var result = await reportService.MarkReviewedAsync(reportId, request.ReviewMessage);
        return result.Status switch
        {
            ListingReportReviewStatus.NotFound => NotFound(new
            {
                message = "This report does not exist."
            }),
            ListingReportReviewStatus.AlreadyReviewed => Conflict(new
            {
                message = "This report has already been reviewed."
            }),
            ListingReportReviewStatus.InvalidMessage => BadRequest(new
            {
                message = "Enter a review message of no more than 1000 characters."
            }),
            _ => Ok(new
            {
                status = "reviewed",
                notificationSent = result.NotificationSent
            })
        };
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ListingReportDto>> Create(CreateListingReportRequestDto request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var reporterId))
        {
            return Unauthorized();
        }

        var result = await reportService.SubmitAsync(reporterId, request);

        return result.Status switch
        {
            ListingReportSubmitStatus.Created => StatusCode(StatusCodes.Status201Created, result.Report),
            ListingReportSubmitStatus.ListingNotFound => NotFound(new
            {
                message = "This listing does not exist."
            }),
            ListingReportSubmitStatus.AlreadyReported => Conflict(new
            {
                message = "You have already reported this listing."
            }),
            _ => BadRequest(new
            {
                message = "Choose one of the supported report reasons."
            })
        };
    }
}

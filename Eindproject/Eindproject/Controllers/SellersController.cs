using Eindproject.DTOs;
using Eindproject.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/sellers")]
public class SellersController(IAccountRepository accountRepository) : ControllerBase
{
    [HttpGet("{sellerId:int}")]
    public async Task<ActionResult<SellerProfileDto>> Get(int sellerId)
    {
        if (sellerId <= 0) return NotFound();

        var user = await accountRepository.GetByIdAsync(sellerId);
        if (user is null) return NotFound();

        var parts = user.Username.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var firstName = parts.Length > 0 ? parts[0] : user.Username;
        var lastName = parts.Length > 1 ? parts[1] : string.Empty;

        var name = string.Join(" ", new[] { firstName, lastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)))
            .Trim();

        return Ok(new SellerProfileDto
        {
            Name = name,
            IsVerified = user.IsVerified,
            JoinedAt = DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc),
            City = user.Profile?.City ?? string.Empty,
            Bio = user.Profile?.Bio ?? string.Empty,
            Rating = user.Profile is { RatingCount: > 0 } ? user.Profile.RatingAverage : null,
            ReviewCount = user.Profile?.RatingCount ?? 0
        });
    }
}

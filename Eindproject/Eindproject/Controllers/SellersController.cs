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

        var firstName = user.FirstName;
        var lastName = user.LastName;

        if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
        {
            var parts = user.Username.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            firstName = parts.Length > 0 ? parts[0] : user.Username;
            lastName = parts.Length > 1 ? parts[1] : string.Empty;
        }

        var name = string.Join(" ", new[] { firstName, lastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)))
            .Trim();

        return Ok(new SellerProfileDto
        {
            Name = name,
            IsVerified = user.IsVerified,
            JoinedAt = DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc),
            City = user.City,
            Bio = user.Bio,
            Rating = null,
            ReviewCount = 0
        });
    }
}

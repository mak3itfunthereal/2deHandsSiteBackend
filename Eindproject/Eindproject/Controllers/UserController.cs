using Eindproject.DTOs;
using Eindproject.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/user")]
[Authorize]
public class UserController(IAccountRepository accountRepository) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<UserProfileDto>> GetProfile()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var user = await accountRepository.GetByIdAsync(userId.Value);
        if (user is null) return Unauthorized();

        return Ok(ToProfile(user));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile(UserProfileDto request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        if (request is null)
            return BadRequest(new { message = "A profile is required." });
        if (request.FirstName is null || string.IsNullOrWhiteSpace(request.FirstName))
            return BadRequest(new { message = "First name is required." });
        if (request.LastName is null)
            return BadRequest(new { message = "Last name must be a string." });
        if (request.Email is null || string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });
        if (request.Phone is null || request.City is null || request.Bio is null)
            return BadRequest(new { message = "Phone, city and bio must be strings." });

        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.Phone.Trim();
        var city = request.City.Trim();
        var bio = request.Bio.Trim();

        if (string.IsNullOrWhiteSpace(firstName))
            return BadRequest(new { message = "First name is required." });
        try
        {
            var parsedEmail = new System.Net.Mail.MailAddress(email);
            if (!string.Equals(parsedEmail.Address, email, StringComparison.OrdinalIgnoreCase)
                || email.Length > 254)
                return BadRequest(new { message = "A valid email is required." });
        }
        catch (FormatException)
        {
            return BadRequest(new { message = "A valid email is required." });
        }

        var user = await accountRepository.GetByIdAsync(userId.Value);
        if (user is null) return Unauthorized();

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)
            && await accountRepository.EmailExistsAsync(email))
            return Conflict(new { message = "An account with that email already exists." });

        user.Email = email;
        user.Username = string.Join(' ', new[] { firstName, lastName }.Where(value => !string.IsNullOrWhiteSpace(value))).Trim();

        await accountRepository.UpdateAsync(user);
        await accountRepository.UpsertProfileAsync(user.Id, city, bio);

        user.Profile = new Models.UserProfile
        {
            UserId = user.Id,
            City = city,
            Bio = bio
        };

        return Ok(ToProfile(user, firstName, lastName));
    }

    private int? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(value, out var id) ? id : null;
    }

    private static UserProfileDto ToProfile(Models.User user, string? firstName = null, string? lastName = null)
    {
        if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
        {
            var parts = user.Username.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            firstName = parts.Length > 0 ? parts[0] : user.Username;
            lastName = parts.Length > 1 ? parts[1] : string.Empty;
        }

        return new UserProfileDto
        {
            FirstName = firstName ?? string.Empty,
            LastName = lastName ?? string.Empty,
            Email = user.Email,
            Phone = string.Empty,
            City = user.Profile?.City ?? string.Empty,
            Bio = user.Profile?.Bio ?? string.Empty
        };
    }
}

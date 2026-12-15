using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController(
    IAccountService accountService,
    IConfiguration configuration) : ControllerBase
{
    private bool IdentityDocumentsEnabled =>
        configuration.GetValue<bool>("IdentityDocuments:Enabled");

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequestDto request)
    {
        await accountService.RequestPasswordResetAsync(request.Email);

        return Ok(new
        {
            message = "If an account exists for that email, a reset link has been sent."
        });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequestDto request)
    {
        var reset = await accountService.ResetPasswordAsync(request);

        if (!reset)
        {
            return BadRequest(new
            {
                message = "The reset token is invalid or expired."
            });
        }

        return Ok(new
        {
            message = "Your password has been reset."
        });
    }

    [HttpPost("register")]
    public async Task<ActionResult<AccountDto>> Register(RegisterRequestDto request)
    {
        var account = await accountService.RegisterAsync(request);

        if (account is null)
        {
            return Conflict(new
            {
                message = "An account with that email already exists."
            });
        }

        return CreatedAtAction(nameof(Me), account);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto request)
    {
        var response = await accountService.LoginAsync(request);

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        return Ok(response);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AccountDto>> Me()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var user = await accountService.GetByIdAsync(userId);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(new AccountDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            IsVerified = user.IsVerified,
            CreatedAt = user.CreatedAt,
            Role = user.Role,
            IdentityVerificationStatus = IdentityDocumentsEnabled
                ? await accountService.GetIdentityVerificationStatusAsync(userId)
                : IdentityDocumentStatus.NotSubmitted,
            IdentityDocumentUploadEnabled = IdentityDocumentsEnabled
        });
    }

    [Authorize]
    [HttpPost("me/identity-document")]
    [RequestSizeLimit(IdentityDocumentValidator.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = IdentityDocumentValidator.MaxRequestBytes)]
    public async Task<IActionResult> UploadIdentityDocument([FromForm] IFormFile? file)
    {
        if (!IdentityDocumentsEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "ID uploads are disabled on this server."
            });
        }

        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Choose an ID image to upload." });
        }

        if (file.Length > IdentityDocumentValidator.MaxFileBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new
            {
                message = "The image must be 5 MB or smaller."
            });
        }

        await using var memory = new MemoryStream((int)file.Length);
        await file.CopyToAsync(memory);
        var documentData = memory.ToArray();

        if (!IdentityDocumentValidator.IsValid(documentData, file.ContentType))
        {
            return BadRequest(new
            {
                message = "Upload a valid JPEG, PNG, or WebP image."
            });
        }

        var saved = await accountService.SubmitIdentityDocumentAsync(
            userId,
            file.ContentType.ToLowerInvariant(),
            documentData);

        if (!saved)
        {
            return Conflict(new
            {
                message = "An ID image is already under review or the account cannot be found."
            });
        }

        return Ok(new { status = IdentityDocumentStatus.Pending });
    }

    [Authorize(Roles = "admin")]
    [HttpGet("identity-documents/pending")]
    public async Task<ActionResult<List<PendingIdentityDocumentDto>>> GetPendingIdentityDocuments()
    {
        if (!IdentityDocumentsEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "ID uploads are disabled on this server."
            });
        }

        return Ok(await accountService.GetPendingIdentityDocumentsAsync());
    }

    [Authorize(Roles = "admin")]
    [HttpGet("{userId:int}/identity-document")]
    public async Task<IActionResult> GetIdentityDocumentForReview(int userId)
    {
        if (!IdentityDocumentsEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "ID uploads are disabled on this server."
            });
        }

        var document = await accountService.GetIdentityDocumentForReviewAsync(userId);
        if (document?.Status != IdentityDocumentStatus.Pending || document.DocumentData is null)
        {
            return NotFound();
        }

        Response.Headers["Cache-Control"] = "no-store, private";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(document.DocumentData, document.ContentType, "identity-document");
    }

    [Authorize(Roles = "admin")]
    [HttpPost("{userId:int}/identity-document/review")]
    public async Task<IActionResult> ReviewIdentityDocument(
        int userId,
        IdentityDocumentReviewRequestDto request)
    {
        if (!IdentityDocumentsEnabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "ID uploads are disabled on this server."
            });
        }

        if (request.Decision is not IdentityDocumentStatus.Verified and not IdentityDocumentStatus.Rejected)
        {
            return BadRequest(new
            {
                message = "Decision must be 'verified' or 'rejected'."
            });
        }

        var status = await accountService.ReviewIdentityDocumentAsync(userId, request.Decision);
        if (status is null)
        {
            return Conflict(new
            {
                message = "There is no pending ID image to review for this account."
            });
        }

        return Ok(new { status });
    }

    private bool TryGetUserId(out int userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(userIdValue, out userId);
    }
}

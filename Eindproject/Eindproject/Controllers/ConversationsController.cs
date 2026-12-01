using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Eindproject.DTOs;
using Eindproject.Services;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/conversations")]
public class ConversationsController(IChatService chatService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ConversationDto>>> GetAll(CancellationToken cancellationToken)
    {
        var conversations = await chatService.GetConversationsAsync(TryGetCurrentUserId(), cancellationToken);
        return Ok(conversations);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ConversationDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var conversation = await chatService.GetConversationByIdAsync(id, TryGetCurrentUserId(), cancellationToken);
        if (conversation is null)
        {
            return NotFound(new { error = $"Conversation with ID {id} not found." });
        }

        return Ok(conversation);
    }

    [HttpPost]
    public async Task<ActionResult<ConversationDto>> StartOrGet(
        [FromBody] CreateConversationRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var conversation = await chatService.StartOrGetConversationAsync(
                request,
                TryGetCurrentUserId(),
                cancellationToken);

            if (conversation is null)
            {
                return NotFound(new { error = $"Listing with ID {request.ListingId} not found." });
            }

            return Ok(conversation);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/messages")]
    public async Task<ActionResult<ConversationDto>> SendMessage(
        int id,
        [FromBody] SendMessageRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await chatService.SendMessageAsync(
                id,
                request,
                TryGetCurrentUserId(),
                cancellationToken);

            if (updated is null)
            {
                return NotFound(new { error = $"Conversation with ID {id} not found." });
            }

            return Ok(updated);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("{id:int}/offer")]
    public async Task<ActionResult<ConversationDto>> UpdateOfferStatus(
        int id,
        [FromBody] UpdateOfferStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await chatService.UpdateOfferStatusAsync(
                id,
                request,
                TryGetCurrentUserId(),
                cancellationToken);

            if (updated is null)
            {
                return NotFound(new { error = $"Conversation with ID {id} not found." });
            }

            return Ok(updated);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (ArgumentException ex)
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

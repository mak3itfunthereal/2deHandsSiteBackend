using Eindproject.DTOs;

namespace Eindproject.Services;

public interface IChatService
{
    Task<IReadOnlyList<ConversationDto>> GetConversationsAsync(
        int? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<ConversationDto?> GetConversationByIdAsync(
        int conversationId,
        int? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<ConversationDto?> StartOrGetConversationAsync(
        CreateConversationRequestDto request,
        int? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<ConversationDto?> SendMessageAsync(
        int conversationId,
        SendMessageRequestDto request,
        int? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<ConversationDto?> UpdateOfferStatusAsync(
        int conversationId,
        UpdateOfferStatusRequestDto request,
        int? actorUserId = null,
        CancellationToken cancellationToken = default);
}

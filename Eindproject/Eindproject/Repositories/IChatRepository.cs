using Eindproject.Models;

namespace Eindproject.Repositories;

public interface IChatRepository
{
    Task EnsureSeedConversationsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Conversation>> GetAllAsync(
        int? participantUserId = null,
        CancellationToken cancellationToken = default);

    Task<Conversation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Conversation?> GetOrCreateForListingAsync(
        int listingId,
        int buyerId,
        CancellationToken cancellationToken = default);

    Task<Conversation?> AddMessageAsync(
        int conversationId,
        int senderId,
        string body,
        decimal? offerAmount,
        CancellationToken cancellationToken = default);

    Task<Dictionary<int, Order>> GetActiveOrdersByListingAsync(
        IEnumerable<int> listingIds,
        CancellationToken cancellationToken = default);

    Task<Order?> LockAcceptedOfferAsync(
        int listingId,
        int buyerId,
        decimal agreedPrice,
        CancellationToken cancellationToken = default);

    Task<bool> RejectOfferAsync(
        int listingId,
        int buyerId,
        decimal? amount,
        CancellationToken cancellationToken = default);

    Task<int> ResolveUserIdAsync(int? preferredUserId, CancellationToken cancellationToken = default);
}

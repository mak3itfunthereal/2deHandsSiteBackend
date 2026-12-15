using Eindproject.Models;

namespace Eindproject.Services;

public interface IOutbidNotificationService
{
    Task<bool> NotifyIfOutbidAsync(
        Listing listing,
        Bid? previousTopBid,
        decimal newAmount,
        int newBidderId,
        CancellationToken cancellationToken = default);
}

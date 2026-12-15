using Eindproject.Repositories;

namespace Eindproject.Services;

public interface IAuctionClosingService
{
    Task<int> CloseExpiredAuctionsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Checks expired auction deadlines, closes auctions, locks the winning order,
/// and emails the winning bidder and seller.
/// </summary>
public class AuctionClosingService(
    IAuctionStore auctionStore,
    IProductRepository productRepository,
    IChatRepository chatRepository,
    IEmailSender emailSender,
    IConfiguration configuration,
    ILogger<AuctionClosingService> logger)
    : IAuctionClosingService
{
    public async Task<int> CloseExpiredAuctionsAsync(CancellationToken cancellationToken = default)
    {
        var expiredIds = auctionStore.GetExpiredListingIds(DateTime.UtcNow);
        if (expiredIds.Count == 0)
        {
            return 0;
        }

        var closedCount = 0;

        foreach (var listingId in expiredIds)
        {
            var listing = await productRepository.GetByIdAsync(listingId, includeArchived: true, cancellationToken);
            if (listing is null ||
                string.Equals(listing.Status, "sold", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(listing.Status, "archived", StringComparison.OrdinalIgnoreCase))
            {
                auctionStore.RemoveAuction(listingId);
                continue;
            }

            var winningBid = listing.Bids
                .Where(b => string.Equals(b.Status, "active", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(b.Status, "accepted", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(b => b.Amount)
                .ThenBy(b => b.CreatedAt)
                .FirstOrDefault();

            var adLink = OutbidNotificationService.ResolveAdLink(configuration, listing.Id);

            if (winningBid is not null)
            {
                await chatRepository.LockAcceptedOfferAsync(
                    listing.Id,
                    winningBid.BidderId,
                    winningBid.Amount,
                    cancellationToken);

                await productRepository.UpdateStatusAsync(listing.Id, "sold", cancellationToken);

                var winnerName = string.IsNullOrWhiteSpace(winningBid.Bidder?.Username)
                    ? "Bidder"
                    : winningBid.Bidder.Username;

                if (!string.IsNullOrWhiteSpace(winningBid.Bidder?.Email))
                {
                    await TrySendAsync(
                        () => emailSender.SendAuctionWonAsync(
                            winningBid.Bidder.Email,
                            winnerName,
                            listing.Title,
                            winningBid.Amount,
                            adLink),
                        "winner",
                        listing.Id);
                }

                if (!string.IsNullOrWhiteSpace(listing.Seller?.Email))
                {
                    await TrySendAsync(
                        () => emailSender.SendAuctionEndedSellerAsync(
                            listing.Seller.Email,
                            listing.Seller.Username,
                            listing.Title,
                            winnerName,
                            winningBid.Amount,
                            adLink),
                        "seller",
                        listing.Id);
                }
            }
            else
            {
                await productRepository.UpdateStatusAsync(listing.Id, "archived", cancellationToken);

                if (!string.IsNullOrWhiteSpace(listing.Seller?.Email))
                {
                    await TrySendAsync(
                        () => emailSender.SendAuctionEndedSellerAsync(
                            listing.Seller.Email,
                            listing.Seller.Username,
                            listing.Title,
                            null,
                            null,
                            adLink),
                        "seller",
                        listing.Id);
                }
            }

            auctionStore.RemoveAuction(listingId);
            closedCount++;
        }

        return closedCount;
    }

    private async Task TrySendAsync(Func<Task> sendAction, string recipientRole, int listingId)
    {
        try
        {
            await sendAction();
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to send auction finished email to {Role} for listing {ListingId}.",
                recipientRole,
                listingId);
        }
    }
}

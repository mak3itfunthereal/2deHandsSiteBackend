namespace Eindproject.Services;

public record ProxyBidEntry(int BidderId, decimal MaxAmount, DateTime CreatedAtUtc);

public interface IAuctionStore
{
    DateTime? GetAuctionEndAt(int listingId);

    void SetAuctionEndAt(int listingId, DateTime? endAtUtc);

    bool IsExpired(int listingId, DateTime? utcNow = null);

    IReadOnlyList<int> GetExpiredListingIds(DateTime utcNow);

    void RemoveAuction(int listingId);

    ProxyBidEntry? GetTopProxyExcept(int listingId, int excludedBidderId);

    void SetProxyMaxBid(int listingId, int bidderId, decimal maxAmount, DateTime createdAtUtc);
}

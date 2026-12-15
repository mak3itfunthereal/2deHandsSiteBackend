namespace Eindproject.Services;

public interface IListingBoostStore
{
    bool IsBoosted(int listingId);

    void SetBoosted(int listingId, bool boosted);

    IReadOnlyCollection<int> GetBoostedIds();
}

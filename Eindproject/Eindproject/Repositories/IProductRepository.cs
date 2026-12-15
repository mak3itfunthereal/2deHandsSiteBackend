using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Repositories;

public interface IProductRepository
{
    Task EnsureSeedDataAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Listing>> GetAllAsync(
        string? query = null,
        string? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? condition = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<Listing?> GetByIdAsync(
        int id,
        bool includeArchived = false,
        CancellationToken cancellationToken = default);

    Task<Dictionary<int, UserProfile>> GetSellerProfilesAsync(
        IEnumerable<int> sellerIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<Category> ResolveOrCreateCategoryAsync(
        string? categoryName,
        CancellationToken cancellationToken = default);

    Task<int> ResolveSellerIdAsync(
        int? preferredSellerId,
        CancellationToken cancellationToken = default);

    Task<Listing> CreateAsync(
        Listing listing,
        IReadOnlyList<string> imageUrls,
        CancellationToken cancellationToken = default);

    Task<Listing?> UpdateAsync(
        int id,
        Action<Listing> updateAction,
        IReadOnlyList<string>? imageUrls,
        CancellationToken cancellationToken = default);

    Task<Listing?> UpdateStatusAsync(
        int id,
        string status,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>?> DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<Bid?> AddBidAsync(
        int listingId,
        int bidderId,
        decimal amount,
        CancellationToken cancellationToken = default);
}

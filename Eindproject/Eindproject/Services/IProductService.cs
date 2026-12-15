using Eindproject.DTOs;

namespace Eindproject.Services;

public interface IProductService
{
    Task<List<ProductDto>> GetAllAsync(ProductFilterQuery filter, int? currentUserId);

    Task<ProductDto?> GetByIdAsync(int id, int? currentUserId);

    Task<(ProductDto? Product, string? Error)> CreateAsync(ProductDto request, int sellerId);

    Task<(ProductDto? Product, int StatusCode, string? Error)> UpdateAsync(int id, ProductDto request, int userId);

    Task<(bool Deleted, int StatusCode)> DeleteAsync(int id, int userId);
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(
        string? query = null,
        string? category = null,
        string? city = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? state = null,
        string? status = null,
        string? sort = null,
        CancellationToken cancellationToken = default);

    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ProductDto> CreateProductAsync(
        ProductDto input,
        int? sellerId = null,
        CancellationToken cancellationToken = default);

    Task<ProductDto?> UpdateProductAsync(
        int id,
        ProductDto input,
        CancellationToken cancellationToken = default);

    Task<ProductDto?> MarkAsSoldAsync(int id, CancellationToken cancellationToken = default);

    Task<ProductDto?> UpdateStatusAsync(
        int id,
        string status,
        CancellationToken cancellationToken = default);

    Task<ProductDto?> SetBoostStatusAsync(
        int id,
        bool boosted,
        CancellationToken cancellationToken = default);

    Task<ProductDto?> SetAuctionEndAtAsync(
        int id,
        DateTime? auctionEndAt,
        int? durationHours = null,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteProductAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> DeleteProductAsync(
        int id,
        bool permanent = false,
        CancellationToken cancellationToken = default);

    Task<BidDto?> AddBidAsync(
        int listingId,
        decimal amount,
        int? bidderId = null,
        CancellationToken cancellationToken = default,
        decimal? maxAmount = null);

    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
}

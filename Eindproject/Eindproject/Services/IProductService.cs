using Eindproject.DTOs;

namespace Eindproject.Services;

public interface IProductService
{
    Task<List<ProductDto>> GetAllAsync(ProductFilterQuery filter, int? currentUserId);

    Task<ProductDto?> GetByIdAsync(int id, int? currentUserId);

    Task<(ProductDto? Product, string? Error)> CreateAsync(ProductDto request, int sellerId);

    Task<(ProductDto? Product, int StatusCode, string? Error)> UpdateAsync(int id, ProductDto request, int userId);

    Task<(bool Deleted, int StatusCode)> DeleteAsync(int id, int userId);
}

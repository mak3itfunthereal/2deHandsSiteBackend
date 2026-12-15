using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Repositories;

public interface IProductRepository
{
    Task<List<Listing>> GetAllAsync(ProductFilterQuery filter);

    Task<Listing?> GetByIdAsync(int id);

    Task<Category?> ResolveCategoryAsync(string? categoryNameOrSlug);

    Task<Listing> CreateAsync(Listing listing);

    Task UpdateAsync(Listing listing, List<string>? newImageUrls);

    Task<bool> DeleteAsync(int id);
}

using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Repositories;

public interface IReviewRepository
{
    Task<ReviewOrderInfo?> GetOrderInfoAsync(int orderId);

    Task<bool> ExistsAsync(int orderId, int reviewerId);

    Task<bool> AddAsync(Review review);

    Task<List<ReviewDto>> GetForSellerAsync(int sellerId);

    Task<string?> GetUsernameAsync(int userId);
}

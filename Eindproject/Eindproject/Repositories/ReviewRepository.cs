using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Repositories;

public class ReviewRepository(ApplicationDbContext context) : IReviewRepository
{
    public async Task<ReviewOrderInfo?> GetOrderInfoAsync(int orderId)
    {
        // orders/listings are read with plain SQL so this feature does not need
        // its own copy of the Order/Listing entity mappings.
        var rows = await context.Database
            .SqlQuery<ReviewOrderInfo>($"""
                SELECT o.buyer_id AS BuyerId, l.seller_id AS SellerId, o.status AS Status
                FROM orders o
                JOIN listings l ON l.id = o.listing_id
                WHERE o.id = {orderId}
                """)
            .ToListAsync();

        return rows.FirstOrDefault();
    }

    public Task<bool> ExistsAsync(int orderId, int reviewerId)
    {
        return context.Set<Review>()
            .AnyAsync(review => review.OrderId == orderId && review.ReviewerId == reviewerId);
    }

    public async Task<bool> AddAsync(Review review)
    {
        context.Set<Review>().Add(review);

        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Unique (order_id, reviewer_id): a parallel request saved the same review.
            context.Entry(review).State = EntityState.Detached;
            return false;
        }
    }

    public Task<List<ReviewDto>> GetForSellerAsync(int sellerId)
    {
        return context.Set<Review>()
            .AsNoTracking()
            .Where(review => review.RevieweeId == sellerId)
            .OrderByDescending(review => review.CreatedAt)
            .Join(
                context.Users,
                review => review.ReviewerId,
                user => user.Id,
                (review, user) => new ReviewDto
                {
                    Id = review.Id,
                    OrderId = review.OrderId,
                    SellerId = review.RevieweeId,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    ReviewerName = user.Username,
                    CreatedAt = DateTime.SpecifyKind(review.CreatedAt, DateTimeKind.Utc)
                })
            .ToListAsync();
    }

    public Task<string?> GetUsernameAsync(int userId)
    {
        return context.Users
            .Where(user => user.Id == userId)
            .Select(user => user.Username)
            .FirstOrDefaultAsync();
    }
}

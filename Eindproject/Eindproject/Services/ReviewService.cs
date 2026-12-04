using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;

namespace Eindproject.Services;

public class ReviewService(IReviewRepository reviewRepository) : IReviewService
{
    public const int MaxCommentLength = 1000;

    public async Task<ReviewSubmitResult> SubmitAsync(int reviewerId, CreateReviewRequestDto request)
    {
        if (request.Rating is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Rating must be between 1 and 5.");
        }

        var order = await reviewRepository.GetOrderInfoAsync(request.OrderId);
        if (order is null)
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.OrderNotFound);
        }

        if (order.SellerId == reviewerId)
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.CannotReviewYourself);
        }

        if (order.BuyerId != reviewerId)
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.NotBuyer);
        }

        if (string.Equals(order.Status, "cancelled", StringComparison.OrdinalIgnoreCase))
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.OrderCancelled);
        }

        if (await reviewRepository.ExistsAsync(request.OrderId, reviewerId))
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.AlreadyReviewed);
        }

        var comment = request.Comment?.Trim();
        if (comment is { Length: > MaxCommentLength })
        {
            comment = comment[..MaxCommentLength];
        }

        var review = new Review
        {
            OrderId = request.OrderId,
            ReviewerId = reviewerId,
            RevieweeId = order.SellerId,
            Rating = (byte)request.Rating,
            Comment = string.IsNullOrEmpty(comment) ? null : comment,
            CreatedAt = DateTime.UtcNow
        };

        if (!await reviewRepository.AddAsync(review))
        {
            return new ReviewSubmitResult(ReviewSubmitStatus.AlreadyReviewed);
        }

        return new ReviewSubmitResult(ReviewSubmitStatus.Created, new ReviewDto
        {
            Id = review.Id,
            OrderId = review.OrderId,
            SellerId = review.RevieweeId,
            Rating = review.Rating,
            Comment = review.Comment,
            ReviewerName = await reviewRepository.GetUsernameAsync(reviewerId) ?? string.Empty,
            CreatedAt = review.CreatedAt
        });
    }

    public async Task<SellerReviewsDto> GetSellerReviewsAsync(int sellerId)
    {
        var reviews = await reviewRepository.GetForSellerAsync(sellerId);

        return new SellerReviewsDto
        {
            SellerId = sellerId,
            Count = reviews.Count,
            Average = reviews.Count == 0
                ? 0
                : Math.Round(reviews.Average(review => review.Rating), 2),
            Reviews = reviews
        };
    }
}

using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;

namespace Eindproject.Tests;

public class ReviewServiceTests
{
    private const int BuyerId = 3;
    private const int SellerId = 9;

    [Fact]
    public async Task BuyerCanReviewSellerOfOrderOnce()
    {
        var repository = new InMemoryReviewRepository();
        var service = new ReviewService(repository);

        var first = await service.SubmitAsync(BuyerId, Request(rating: 4, comment: "  Fast and friendly  "));
        var second = await service.SubmitAsync(BuyerId, Request(rating: 5));

        Assert.Equal(ReviewSubmitStatus.Created, first.Status);
        Assert.Equal(SellerId, first.Review?.SellerId);
        Assert.Equal("Fast and friendly", repository.Reviews.Single().Comment);
        Assert.Equal(SellerId, repository.Reviews.Single().RevieweeId);
        Assert.Equal(ReviewSubmitStatus.AlreadyReviewed, second.Status);
    }

    [Fact]
    public async Task SellerCannotReviewThemself()
    {
        var service = new ReviewService(new InMemoryReviewRepository());

        var result = await service.SubmitAsync(SellerId, Request());

        Assert.Equal(ReviewSubmitStatus.CannotReviewYourself, result.Status);
    }

    [Fact]
    public async Task OnlyTheBuyerCanReview()
    {
        var service = new ReviewService(new InMemoryReviewRepository());

        var result = await service.SubmitAsync(42, Request());

        Assert.Equal(ReviewSubmitStatus.NotBuyer, result.Status);
    }

    [Fact]
    public async Task UnknownAndCancelledOrdersAreRejected()
    {
        var repository = new InMemoryReviewRepository();
        var service = new ReviewService(repository);

        var unknown = await service.SubmitAsync(BuyerId, Request(orderId: 999));
        repository.Order.Status = "cancelled";
        var cancelled = await service.SubmitAsync(BuyerId, Request());

        Assert.Equal(ReviewSubmitStatus.OrderNotFound, unknown.Status);
        Assert.Equal(ReviewSubmitStatus.OrderCancelled, cancelled.Status);
        Assert.Empty(repository.Reviews);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task RatingOutsideOneToFiveThrows(int rating)
    {
        var service = new ReviewService(new InMemoryReviewRepository());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.SubmitAsync(BuyerId, Request(rating: rating)));
    }

    [Fact]
    public async Task SellerSummaryHasAverageAndCount()
    {
        var repository = new InMemoryReviewRepository();
        repository.Reviews.AddRange([
            new Review { Id = 1, RevieweeId = SellerId, Rating = 5 },
            new Review { Id = 2, RevieweeId = SellerId, Rating = 4 },
            new Review { Id = 3, RevieweeId = 77, Rating = 1 }
        ]);
        var service = new ReviewService(repository);

        var summary = await service.GetSellerReviewsAsync(SellerId);
        var empty = await service.GetSellerReviewsAsync(123);

        Assert.Equal(2, summary.Count);
        Assert.Equal(4.5, summary.Average);
        Assert.Equal(0, empty.Count);
        Assert.Equal(0, empty.Average);
    }

    private static CreateReviewRequestDto Request(int orderId = 1, int rating = 5, string? comment = null) =>
        new() { OrderId = orderId, Rating = rating, Comment = comment };

    private sealed class InMemoryReviewRepository : IReviewRepository
    {
        public ReviewOrderInfo Order { get; } = new() { BuyerId = BuyerId, SellerId = SellerId, Status = "accepted" };

        public List<Review> Reviews { get; } = [];

        public Task<ReviewOrderInfo?> GetOrderInfoAsync(int orderId) =>
            Task.FromResult(orderId == 1 ? Order : null);

        public Task<bool> ExistsAsync(int orderId, int reviewerId) =>
            Task.FromResult(Reviews.Any(r => r.OrderId == orderId && r.ReviewerId == reviewerId));

        public Task<bool> AddAsync(Review review)
        {
            review.Id = Reviews.Count + 1;
            Reviews.Add(review);
            return Task.FromResult(true);
        }

        public Task<List<ReviewDto>> GetForSellerAsync(int sellerId) =>
            Task.FromResult(Reviews
                .Where(r => r.RevieweeId == sellerId)
                .Select(r => new ReviewDto { Id = r.Id, SellerId = r.RevieweeId, Rating = r.Rating })
                .ToList());

        public Task<string?> GetUsernameAsync(int userId) => Task.FromResult<string?>("buyer");
    }
}

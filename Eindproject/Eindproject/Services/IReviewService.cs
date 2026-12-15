using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Services;

public interface IReviewService
{
    Task<ReviewSubmitResult> SubmitAsync(int reviewerId, CreateReviewRequestDto request);

    Task<SellerReviewsDto> GetSellerReviewsAsync(int sellerId);
}

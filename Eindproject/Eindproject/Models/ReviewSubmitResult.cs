namespace Eindproject.Models;

public enum ReviewSubmitStatus
{
    Created,
    OrderNotFound,
    NotBuyer,
    OrderCancelled,
    CannotReviewYourself,
    AlreadyReviewed
}

public record ReviewSubmitResult(ReviewSubmitStatus Status, Eindproject.DTOs.ReviewDto? Review = null);

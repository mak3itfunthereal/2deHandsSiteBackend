namespace Eindproject.Models;

public enum ListingReportReviewStatus
{
    Reviewed,
    NotFound,
    InvalidMessage,
    AlreadyReviewed
}

public record ListingReportReviewResult(
    ListingReportReviewStatus Status,
    bool NotificationSent = false);

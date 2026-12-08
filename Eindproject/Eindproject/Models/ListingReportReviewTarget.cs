namespace Eindproject.Models;

public record ListingReportReviewTarget(
    int ListingId,
    string ReporterEmail,
    string Status,
    string? ReviewMessage,
    bool ReviewEmailSent);

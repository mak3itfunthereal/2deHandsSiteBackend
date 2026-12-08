using Eindproject.DTOs;

namespace Eindproject.Models;

public enum ListingReportSubmitStatus
{
    Created,
    ListingNotFound,
    AlreadyReported,
    InvalidReason
}

public record ListingReportResult(ListingReportSubmitStatus Status, ListingReportDto? Report = null);

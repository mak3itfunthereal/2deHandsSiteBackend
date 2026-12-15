using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using System.Net.Mail;

namespace Eindproject.Services;

public class ListingReportService(
    IListingReportRepository reportRepository,
    IEmailSender emailSender,
    ILogger<ListingReportService> logger)
    : IListingReportService
{
    private static readonly HashSet<string> AllowedReasons = new(StringComparer.Ordinal)
    {
        "scam",
        "fake",
        "offensive"
    };

    public async Task<ListingReportResult> SubmitAsync(
        int reporterId,
        CreateListingReportRequestDto request)
    {
        if (!AllowedReasons.Contains(request.Reason))
        {
            return new ListingReportResult(ListingReportSubmitStatus.InvalidReason);
        }

        if (!await reportRepository.ListingExistsAsync(request.ListingId))
        {
            return new ListingReportResult(ListingReportSubmitStatus.ListingNotFound);
        }

        if (await reportRepository.ExistsAsync(request.ListingId, reporterId))
        {
            return new ListingReportResult(ListingReportSubmitStatus.AlreadyReported);
        }

        var report = new ListingReport
        {
            ListingId = request.ListingId,
            ReporterId = reporterId,
            Reason = request.Reason,
            CreatedAt = DateTime.UtcNow
        };

        if (!await reportRepository.AddAsync(report))
        {
            return new ListingReportResult(ListingReportSubmitStatus.AlreadyReported);
        }

        return new ListingReportResult(ListingReportSubmitStatus.Created, new ListingReportDto
        {
            Id = report.Id,
            ListingId = report.ListingId,
            ReporterId = report.ReporterId,
            Reason = report.Reason,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            ReviewEmailSent = report.ReviewEmailSent
        });
    }

    public Task<List<ListingReportDto>> GetAllAsync() => reportRepository.GetAllAsync();

    public async Task<ListingReportReviewResult> MarkReviewedAsync(int reportId, string reviewMessage)
    {
        if (string.IsNullOrWhiteSpace(reviewMessage) || reviewMessage.Trim().Length > 1000)
        {
            return new ListingReportReviewResult(ListingReportReviewStatus.InvalidMessage);
        }

        var message = reviewMessage.Trim();
        var target = await reportRepository.GetReviewTargetAsync(reportId);
        if (target is null)
        {
            return new ListingReportReviewResult(ListingReportReviewStatus.NotFound);
        }

        if (target.Status == "pending")
        {
            if (!await reportRepository.MarkReviewedAsync(reportId, message))
            {
                return new ListingReportReviewResult(ListingReportReviewStatus.NotFound);
            }
        }
        else if (target.Status != "reviewed" || target.ReviewMessage != message)
        {
            return new ListingReportReviewResult(ListingReportReviewStatus.AlreadyReviewed);
        }

        if (target.ReviewEmailSent)
        {
            return new ListingReportReviewResult(ListingReportReviewStatus.Reviewed, true);
        }

        try
        {
            if (!await emailSender.SendListingReportReviewAsync(
                    target.ReporterEmail,
                    target.ListingId,
                    message))
            {
                return new ListingReportReviewResult(ListingReportReviewStatus.Reviewed);
            }
        }
        catch (Exception exception) when (
            exception is SmtpException or InvalidOperationException or FormatException)
        {
            logger.LogError(
                exception,
                "Could not send the review email for listing report {ReportId}.",
                reportId);
            return new ListingReportReviewResult(ListingReportReviewStatus.Reviewed);
        }

        if (!await reportRepository.MarkReviewEmailSentAsync(reportId))
        {
            logger.LogWarning(
                "The review email was sent for listing report {ReportId}, but its delivery status could not be saved.",
                reportId);
            return new ListingReportReviewResult(ListingReportReviewStatus.Reviewed);
        }

        return new ListingReportReviewResult(ListingReportReviewStatus.Reviewed, true);
    }
}

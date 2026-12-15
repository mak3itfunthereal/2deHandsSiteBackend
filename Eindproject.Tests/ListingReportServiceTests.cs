using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eindproject.Tests;

public class ListingReportServiceTests
{
    [Theory]
    [InlineData("scam")]
    [InlineData("fake")]
    [InlineData("offensive")]
    public async Task SupportedReasonCreatesReport(string reason)
    {
        var repository = new InMemoryListingReportRepository();
        var service = CreateService(repository);

        var result = await service.SubmitAsync(
            12,
            new CreateListingReportRequestDto { ListingId = 24, Reason = reason });

        Assert.Equal(ListingReportSubmitStatus.Created, result.Status);
        Assert.Equal(reason, repository.Reports.Single().Reason);
        Assert.Equal(12, repository.Reports.Single().ReporterId);
        Assert.Equal("pending", repository.Reports.Single().Status);
    }

    [Theory]
    [InlineData("spam")]
    [InlineData("SCAM")]
    [InlineData("")]
    public async Task UnsupportedReasonIsRejected(string reason)
    {
        var repository = new InMemoryListingReportRepository();
        var service = CreateService(repository);

        var result = await service.SubmitAsync(
            12,
            new CreateListingReportRequestDto { ListingId = 24, Reason = reason });

        Assert.Equal(ListingReportSubmitStatus.InvalidReason, result.Status);
        Assert.Empty(repository.Reports);
    }

    [Fact]
    public async Task MissingListingAndDuplicateReportAreRejected()
    {
        var repository = new InMemoryListingReportRepository { ListingExists = false };
        var service = CreateService(repository);

        var missing = await service.SubmitAsync(
            12,
            new CreateListingReportRequestDto { ListingId = 99, Reason = "scam" });
        repository.ListingExists = true;
        var created = await service.SubmitAsync(
            12,
            new CreateListingReportRequestDto { ListingId = 24, Reason = "scam" });
        var duplicate = await service.SubmitAsync(
            12,
            new CreateListingReportRequestDto { ListingId = 24, Reason = "fake" });

        Assert.Equal(ListingReportSubmitStatus.ListingNotFound, missing.Status);
        Assert.Equal(ListingReportSubmitStatus.Created, created.Status);
        Assert.Equal(ListingReportSubmitStatus.AlreadyReported, duplicate.Status);
        Assert.Single(repository.Reports);
    }

    [Fact]
    public async Task MarkReviewedStoresMessageAndSendsEmail()
    {
        var repository = new InMemoryListingReportRepository();
        var emailSender = new TestEmailSender();
        var service = CreateService(repository, emailSender);
        var report = new ListingReport { Id = 1, ListingId = 24, Status = "pending" };
        repository.Reports.Add(report);

        var result = await service.MarkReviewedAsync(report.Id, "We reviewed your report.");

        Assert.Equal(ListingReportReviewStatus.Reviewed, result.Status);
        Assert.True(result.NotificationSent);
        Assert.Equal("reviewed", report.Status);
        Assert.Equal("We reviewed your report.", report.ReviewMessage);
        Assert.True(report.ReviewEmailSent);
        Assert.Equal("reporter@example.test", emailSender.LastEmail);
        Assert.Equal(24, emailSender.LastListingId);
        Assert.Equal("We reviewed your report.", emailSender.LastMessage);
    }

    [Fact]
    public async Task FailedEmailCanBeRetriedWithoutReplacingTheReviewMessage()
    {
        var repository = new InMemoryListingReportRepository();
        var emailSender = new TestEmailSender { SendResult = false };
        var service = CreateService(repository, emailSender);
        repository.Reports.Add(new ListingReport { Id = 1, ListingId = 24, Status = "pending" });

        var firstAttempt = await service.MarkReviewedAsync(1, "We reviewed your report.");
        emailSender.SendResult = true;
        var retry = await service.MarkReviewedAsync(1, "We reviewed your report.");

        Assert.False(firstAttempt.NotificationSent);
        Assert.True(retry.NotificationSent);
        Assert.Equal("reviewed", repository.Reports.Single().Status);
        Assert.True(repository.Reports.Single().ReviewEmailSent);
        Assert.Equal(2, emailSender.SendCount);
    }

    [Fact]
    public async Task ReviewRequiresNonWhitespaceMessageAndExistingReport()
    {
        var repository = new InMemoryListingReportRepository();
        var service = CreateService(repository);

        var empty = await service.MarkReviewedAsync(1, "   ");
        var missing = await service.MarkReviewedAsync(999, "Message");

        Assert.Equal(ListingReportReviewStatus.InvalidMessage, empty.Status);
        Assert.Equal(ListingReportReviewStatus.NotFound, missing.Status);
    }

    private static ListingReportService CreateService(
        InMemoryListingReportRepository repository,
        TestEmailSender? emailSender = null) =>
        new(repository, emailSender ?? new TestEmailSender(), NullLogger<ListingReportService>.Instance);

    private sealed class InMemoryListingReportRepository : IListingReportRepository
    {
        public bool ListingExists { get; set; } = true;
        public List<ListingReport> Reports { get; } = [];

        public Task<bool> ListingExistsAsync(int listingId) => Task.FromResult(ListingExists);

        public Task<bool> ExistsAsync(int listingId, int reporterId) =>
            Task.FromResult(Reports.Any(report =>
                report.ListingId == listingId && report.ReporterId == reporterId));

        public Task<bool> AddAsync(ListingReport report)
        {
            report.Id = Reports.Count + 1;
            Reports.Add(report);
            return Task.FromResult(true);
        }

        public Task<List<ListingReportDto>> GetAllAsync() =>
            Task.FromResult(new List<ListingReportDto>());

        public Task<ListingReportReviewTarget?> GetReviewTargetAsync(int reportId)
        {
            var report = Reports.SingleOrDefault(item => item.Id == reportId);
            return Task.FromResult(report is null
                ? null
                : new ListingReportReviewTarget(
                    report.ListingId,
                    "reporter@example.test",
                    report.Status,
                    report.ReviewMessage,
                    report.ReviewEmailSent));
        }

        public Task<bool> MarkReviewedAsync(int reportId, string reviewMessage)
        {
            var report = Reports.SingleOrDefault(item => item.Id == reportId);
            if (report is null) return Task.FromResult(false);
            report.Status = "reviewed";
            report.ReviewMessage = reviewMessage;
            return Task.FromResult(true);
        }

        public Task<bool> MarkReviewEmailSentAsync(int reportId)
        {
            var report = Reports.SingleOrDefault(item => item.Id == reportId);
            if (report is null) return Task.FromResult(false);
            report.ReviewEmailSent = true;
            return Task.FromResult(true);
        }
    }

    private sealed class TestEmailSender : IEmailSender
    {
        public bool SendResult { get; set; } = true;
        public int SendCount { get; private set; }
        public string? LastEmail { get; private set; }
        public int LastListingId { get; private set; }
        public string? LastMessage { get; private set; }

        public Task SendPasswordResetAsync(string email, string resetLink) => Task.CompletedTask;

        public Task<bool> SendListingReportReviewAsync(
            string email,
            int listingId,
            string reviewMessage)
        {
            SendCount++;
            LastEmail = email;
            LastListingId = listingId;
            LastMessage = reviewMessage;
            return Task.FromResult(SendResult);
        }

        public Task SendOutbidNotificationAsync(
            string email,
            string bidderName,
            string listingTitle,
            decimal previousAmount,
            decimal newAmount,
            string adLink) =>
            Task.CompletedTask;

        public Task SendAuctionWonAsync(
            string email,
            string winnerName,
            string listingTitle,
            decimal winningAmount,
            string adLink) =>
            Task.CompletedTask;

        public Task SendAuctionEndedSellerAsync(
            string email,
            string sellerName,
            string listingTitle,
            string? winnerName,
            decimal? winningAmount,
            string adLink) =>
            Task.CompletedTask;
    }
}

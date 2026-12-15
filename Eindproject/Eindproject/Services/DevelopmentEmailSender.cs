using Microsoft.Extensions.Logging;

namespace Eindproject.Services;

public class DevelopmentEmailSender(ILogger<DevelopmentEmailSender> logger)
    : IEmailSender
{
    public Task SendPasswordResetAsync(string email, string resetLink)
    {
        logger.LogWarning(
            "Development password reset email for {Email}. Reset link: {ResetLink}",
            email,
            resetLink);

        return Task.CompletedTask;
    }

    public Task<bool> SendListingReportReviewAsync(string email, int listingId, string reviewMessage)
    {
        logger.LogInformation(
            "Development listing report review email prepared for listing {ListingId}.",
            listingId);

        return Task.FromResult(false);
    }

    public Task SendOutbidNotificationAsync(
        string email,
        string bidderName,
        string listingTitle,
        decimal previousAmount,
        decimal newAmount,
        string adLink)
    {
        logger.LogInformation(
            "Development outbid alert for {Email} ({BidderName}) on '{ListingTitle}': previous €{PreviousAmount}, new €{NewAmount}. Link: {AdLink}",
            email,
            bidderName,
            listingTitle,
            previousAmount,
            newAmount,
            adLink);

        return Task.CompletedTask;
    }

    public Task SendAuctionWonAsync(
        string email,
        string winnerName,
        string listingTitle,
        decimal winningAmount,
        string adLink)
    {
        logger.LogInformation(
            "Development auction won email for {Email} ({WinnerName}) on '{ListingTitle}': €{Amount}. Link: {AdLink}",
            email, winnerName, listingTitle, winningAmount, adLink);
        return Task.CompletedTask;
    }

    public Task SendAuctionEndedSellerAsync(
        string email,
        string sellerName,
        string listingTitle,
        string? winnerName,
        decimal? winningAmount,
        string adLink)
    {
        logger.LogInformation(
            "Development auction ended seller email for {Email} ({SellerName}) on '{ListingTitle}': winner={Winner}, amount={Amount}. Link: {AdLink}",
            email, sellerName, listingTitle, winnerName ?? "none", winningAmount, adLink);
        return Task.CompletedTask;
    }
}

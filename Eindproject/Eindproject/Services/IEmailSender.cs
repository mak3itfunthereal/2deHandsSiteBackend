namespace Eindproject.Services;

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string resetLink);

    Task<bool> SendListingReportReviewAsync(string email, int listingId, string reviewMessage);
    Task SendOutbidNotificationAsync(
        string email,
        string bidderName,
        string listingTitle,
        decimal previousAmount,
        decimal newAmount,
        string adLink);

    Task SendAuctionWonAsync(
        string email,
        string winnerName,
        string listingTitle,
        decimal winningAmount,
        string adLink);

    Task SendAuctionEndedSellerAsync(
        string email,
        string sellerName,
        string listingTitle,
        string? winnerName,
        decimal? winningAmount,
        string adLink);
}

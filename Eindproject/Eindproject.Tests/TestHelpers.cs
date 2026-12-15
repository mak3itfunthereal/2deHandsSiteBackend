using Eindproject.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eindproject.Tests;

public record SentOutbidEmail(
    string Email,
    string BidderName,
    string ListingTitle,
    decimal PreviousAmount,
    decimal NewAmount,
    string AdLink);

public record SentAuctionWonEmail(
    string Email,
    string WinnerName,
    string ListingTitle,
    decimal WinningAmount,
    string AdLink);

public record SentAuctionEndedSellerEmail(
    string Email,
    string SellerName,
    string ListingTitle,
    string? WinnerName,
    decimal? WinningAmount,
    string AdLink);

public class FakeEmailSender : IEmailSender
{
    public List<SentOutbidEmail> SentOutbidEmails { get; } = new();
    public List<SentAuctionWonEmail> SentAuctionWonEmails { get; } = new();
    public List<SentAuctionEndedSellerEmail> SentAuctionEndedSellerEmails { get; } = new();
    public bool ThrowOnOutbidEmail { get; set; }

    public Task SendPasswordResetAsync(string email, string resetLink) => Task.CompletedTask;

    public Task<bool> SendListingReportReviewAsync(string email, int listingId, string reviewMessage) =>
        Task.FromResult(false);

    public Task SendOutbidNotificationAsync(
        string email,
        string bidderName,
        string listingTitle,
        decimal previousAmount,
        decimal newAmount,
        string adLink)
    {
        if (ThrowOnOutbidEmail)
        {
            throw new InvalidOperationException("Simulated SMTP outage.");
        }

        SentOutbidEmails.Add(new SentOutbidEmail(
            email,
            bidderName,
            listingTitle,
            previousAmount,
            newAmount,
            adLink));
        return Task.CompletedTask;
    }

    public Task SendAuctionWonAsync(
        string email,
        string winnerName,
        string listingTitle,
        decimal winningAmount,
        string adLink)
    {
        SentAuctionWonEmails.Add(new SentAuctionWonEmail(email, winnerName, listingTitle, winningAmount, adLink));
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
        SentAuctionEndedSellerEmails.Add(new SentAuctionEndedSellerEmail(
            email, sellerName, listingTitle, winnerName, winningAmount, adLink));
        return Task.CompletedTask;
    }

    public static IConfiguration CreateTestConfiguration(string baseUrl = "https://eindproject-meld.vercel.app")
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Frontend:BaseUrl"] = baseUrl
            })
            .Build();
    }
}

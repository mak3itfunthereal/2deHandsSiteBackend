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

public class FakeEmailSender : IEmailSender
{
    public List<SentOutbidEmail> SentOutbidEmails { get; } = new();
    public bool ThrowOnOutbidEmail { get; set; }

    public Task SendPasswordResetAsync(string email, string resetLink) => Task.CompletedTask;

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

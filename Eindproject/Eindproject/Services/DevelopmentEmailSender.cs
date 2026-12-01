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
}

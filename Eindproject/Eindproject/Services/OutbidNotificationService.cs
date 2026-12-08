namespace Eindproject.Services;

public class OutbidNotificationService(
    IEmailSender emailSender,
    IConfiguration configuration,
    ILogger<OutbidNotificationService> logger)
    : IOutbidNotificationService
{
    private const string DefaultFrontendBaseUrl = "https://eindproject-meld.vercel.app";

    public async Task<bool> NotifyIfOutbidAsync(
        Models.Listing listing,
        Models.Bid? previousTopBid,
        decimal newAmount,
        int newBidderId,
        CancellationToken cancellationToken = default)
    {
        if (previousTopBid is null)
        {
            return false;
        }

        // Trigger only when another bidder strictly surpasses the previous top bid
        if (newAmount <= previousTopBid.Amount || previousTopBid.BidderId == newBidderId)
        {
            return false;
        }

        var recipientEmail = previousTopBid.Bidder?.Email;
        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            return false;
        }

        var bidderName = string.IsNullOrWhiteSpace(previousTopBid.Bidder?.Username)
            ? "Bidder"
            : previousTopBid.Bidder!.Username;

        var adLink = ResolveAdLink(configuration, listing.Id);

        try
        {
            await emailSender.SendOutbidNotificationAsync(
                recipientEmail,
                bidderName,
                listing.Title,
                previousTopBid.Amount,
                newAmount,
                adLink);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to send outbid notification email to {Email} for listing {ListingId}.",
                recipientEmail,
                listing.Id);
            return false;
        }
    }

    public static string ResolveAdLink(IConfiguration configuration, int listingId)
    {
        return $"{ResolveFrontendBaseUrl(configuration)}/#/product/{listingId}";
    }

    private static string ResolveFrontendBaseUrl(IConfiguration configuration)
    {
        var configuredBase = configuration["Frontend:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(configuredBase))
        {
            return configuredBase.TrimEnd('/');
        }

        var resetUrl = configuration["PasswordReset:FrontendUrl"];
        if (!string.IsNullOrWhiteSpace(resetUrl) &&
            Uri.TryCreate(resetUrl, UriKind.Absolute, out var uri))
        {
            return $"{uri.Scheme}://{uri.Authority}";
        }

        return DefaultFrontendBaseUrl;
    }
}

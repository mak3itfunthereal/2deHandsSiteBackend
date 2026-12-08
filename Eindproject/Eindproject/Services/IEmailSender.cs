namespace Eindproject.Services;

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string resetLink);

    Task<bool> SendListingReportReviewAsync(string email, int listingId, string reviewMessage);
}

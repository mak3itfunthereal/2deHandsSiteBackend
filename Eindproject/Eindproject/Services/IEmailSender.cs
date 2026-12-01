namespace Eindproject.Services;

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string resetLink);

    Task SendOutbidNotificationAsync(
        string email,
        string bidderName,
        string listingTitle,
        decimal previousAmount,
        decimal newAmount,
        string adLink);
}

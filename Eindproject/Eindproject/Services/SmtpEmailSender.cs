using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Eindproject.Models;

namespace Eindproject.Services;

#pragma warning disable SYSLIB0014
public class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    private readonly EmailOptions emailOptions = options.Value;

    public async Task SendPasswordResetAsync(string email, string resetLink)
    {
        var body = "<p>Use the following link to reset your password:</p>"
            + $"<p><a href=\"{WebUtility.HtmlEncode(resetLink)}\">Reset password</a></p>";

        await SendHtmlEmailAsync(email, "Reset your password", body);
    }

    public async Task SendOutbidNotificationAsync(
        string email,
        string bidderName,
        string listingTitle,
        decimal previousAmount,
        decimal newAmount,
        string adLink)
    {
        var safeName = WebUtility.HtmlEncode(bidderName);
        var safeTitle = WebUtility.HtmlEncode(listingTitle);
        var safeLink = WebUtility.HtmlEncode(adLink);

        var body =
            $"<p>Hi {safeName},</p>"
            + $"<p>Someone placed a higher bid of <strong>€{newAmount:0.00}</strong> on <strong>{safeTitle}</strong> "
            + $"(your previous bid was €{previousAmount:0.00}).</p>"
            + $"<p><a href=\"{safeLink}\">View listing and place a new bid</a></p>";

        await SendHtmlEmailAsync(email, $"You have been outbid on {listingTitle}", body);
    }

    public async Task SendAuctionWonAsync(
        string email,
        string winnerName,
        string listingTitle,
        decimal winningAmount,
        string adLink)
    {
        var body =
            $"<p>Hi {WebUtility.HtmlEncode(winnerName)},</p>"
            + $"<p>Congratulations! You won the auction for <strong>{WebUtility.HtmlEncode(listingTitle)}</strong> "
            + $"with a winning bid of <strong>€{winningAmount:0.00}</strong>.</p>"
            + $"<p><a href=\"{WebUtility.HtmlEncode(adLink)}\">Complete your order</a></p>";

        await SendHtmlEmailAsync(email, $"You won the auction: {listingTitle}", body);
    }

    public async Task SendAuctionEndedSellerAsync(
        string email,
        string sellerName,
        string listingTitle,
        string? winnerName,
        decimal? winningAmount,
        string adLink)
    {
        var safeTitle = WebUtility.HtmlEncode(listingTitle);
        var details = winningAmount.HasValue && !string.IsNullOrWhiteSpace(winnerName)
            ? $"The auction for <strong>{safeTitle}</strong> has ended. Winner: <strong>{WebUtility.HtmlEncode(winnerName)}</strong> (€{winningAmount.Value:0.00})."
            : $"The auction for <strong>{safeTitle}</strong> has ended without bids.";

        var body =
            $"<p>Hi {WebUtility.HtmlEncode(sellerName)},</p>"
            + $"<p>{details}</p>"
            + $"<p><a href=\"{WebUtility.HtmlEncode(adLink)}\">View listing</a></p>";

        await SendHtmlEmailAsync(email, $"Auction ended: {listingTitle}", body);
    }

    private async Task SendHtmlEmailAsync(string toEmail, string subject, string htmlBody)
    {
        ValidateOptions();

        using var message = new MailMessage
        {
            From = new MailAddress(emailOptions.FromAddress, emailOptions.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(emailOptions.Host, emailOptions.Port)
        {
            EnableSsl = emailOptions.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(
                emailOptions.Username,
                emailOptions.Password)
        };

        await client.SendMailAsync(message);
    }

    public async Task<bool> SendListingReportReviewAsync(
        string email,
        int listingId,
        string reviewMessage)
    {
        ValidateOptions();

        using var message = new MailMessage
        {
            From = new MailAddress(emailOptions.FromAddress, emailOptions.FromName),
            Subject = $"Update about your report for listing #{listingId}",
            Body = $"We reviewed your report for listing #{listingId}.\n\n"
                + $"{reviewMessage}\n\n"
                + "Thank you for helping us keep the marketplace safe.",
            IsBodyHtml = false
        };
        message.To.Add(email);

        using var client = new SmtpClient(emailOptions.Host, emailOptions.Port)
        {
            EnableSsl = emailOptions.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(
                emailOptions.Username,
                emailOptions.Password)
        };

        await client.SendMailAsync(message);
        return true;
    }

    private void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(emailOptions.Host)
            || emailOptions.Port <= 0
            || string.IsNullOrWhiteSpace(emailOptions.FromAddress))
        {
            throw new InvalidOperationException(
                "Email SMTP settings are incomplete.");
        }
    }
}
#pragma warning restore SYSLIB0014

namespace Eindproject.Models;

public class ListingReport
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int ReporterId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string Status { get; set; } = "pending";

    public DateTime CreatedAt { get; set; }

    public string? ReviewMessage { get; set; }

    public bool ReviewEmailSent { get; set; }
}

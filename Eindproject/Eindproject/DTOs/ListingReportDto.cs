namespace Eindproject.DTOs;

public class ListingReportDto
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int ReporterId { get; set; }

    public string ReporterName { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string? ReviewMessage { get; set; }

    public bool ReviewEmailSent { get; set; }
}

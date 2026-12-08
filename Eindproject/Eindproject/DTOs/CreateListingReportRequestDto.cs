using System.ComponentModel.DataAnnotations;

namespace Eindproject.DTOs;

public class CreateListingReportRequestDto
{
    [Range(1, int.MaxValue)]
    public int ListingId { get; set; }

    [Required]
    public string Reason { get; set; } = string.Empty;
}

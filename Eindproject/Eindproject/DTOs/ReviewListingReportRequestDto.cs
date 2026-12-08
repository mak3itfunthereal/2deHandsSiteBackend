using System.ComponentModel.DataAnnotations;

namespace Eindproject.DTOs;

public class ReviewListingReportRequestDto
{
    [Required]
    [StringLength(1000)]
    public string ReviewMessage { get; set; } = string.Empty;
}

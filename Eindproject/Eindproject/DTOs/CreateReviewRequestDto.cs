using System.ComponentModel.DataAnnotations;

namespace Eindproject.DTOs;

public class CreateReviewRequestDto
{
    [Range(1, int.MaxValue)]
    public int OrderId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }
}

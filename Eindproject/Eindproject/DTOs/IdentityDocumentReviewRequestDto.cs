using System.ComponentModel.DataAnnotations;

namespace Eindproject.DTOs;

public class IdentityDocumentReviewRequestDto
{
    [Required]
    public string Decision { get; set; } = string.Empty;
}

using Eindproject.Models;

namespace Eindproject.DTOs;

public class AccountDto
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Role { get; set; } = string.Empty;

    public string IdentityVerificationStatus { get; set; } =
        IdentityDocumentStatus.NotSubmitted;

    public bool IdentityDocumentUploadEnabled { get; set; }
}

namespace Eindproject.DTOs;

public class PendingIdentityDocumentDto
{
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}

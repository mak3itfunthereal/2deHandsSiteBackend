namespace Eindproject.Models;

public class IdentityDocument
{
    public int UserId { get; set; }

    public byte[]? DocumentData { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public string Status { get; set; } = IdentityDocumentStatus.Pending;

    public DateTime UploadedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }
}

namespace Eindproject.DTOs;

public class ReviewDto
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int SellerId { get; set; }

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public string ReviewerName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}

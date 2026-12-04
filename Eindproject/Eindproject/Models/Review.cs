namespace Eindproject.Models;

public class Review
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ReviewerId { get; set; }

    public int RevieweeId { get; set; }

    public byte Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }
}

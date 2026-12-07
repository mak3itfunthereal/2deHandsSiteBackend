namespace Eindproject.DTOs;

public class SellerProfileDto
{
    public string Name { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    public DateTime JoinedAt { get; set; }

    public string City { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    public decimal? Rating { get; set; }

    public int ReviewCount { get; set; }
}

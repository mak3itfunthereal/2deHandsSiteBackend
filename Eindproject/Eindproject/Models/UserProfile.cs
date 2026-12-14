namespace Eindproject.Models;

public class UserProfile
{
    public int UserId { get; set; }

    public string? Bio { get; set; }

    public string? AvatarUrl { get; set; }

    public string? City { get; set; }

    public string? PostalCode { get; set; }

    public string CountryCode { get; set; } = "NL";

    public decimal RatingAverage { get; set; }

    public int RatingCount { get; set; }

    public User? User { get; set; }
}

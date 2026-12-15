namespace Eindproject.Models;

public class Favorite
{
    public int UserId { get; set; }

    public int ListingId { get; set; }

    public DateTime CreatedAt { get; set; }

    public User? User { get; set; }

    public Listing? Listing { get; set; }
}

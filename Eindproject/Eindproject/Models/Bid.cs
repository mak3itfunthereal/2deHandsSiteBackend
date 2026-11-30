namespace Eindproject.Models;

public class Bid
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int BidderId { get; set; }

    public decimal Amount { get; set; }

    public string Status { get; set; } = "active";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Listing? Listing { get; set; }

    public User? Bidder { get; set; }
}

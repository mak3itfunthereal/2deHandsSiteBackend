namespace Eindproject.Models;

public class Conversation
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int BuyerId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Listing? Listing { get; set; }

    public User? Buyer { get; set; }

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

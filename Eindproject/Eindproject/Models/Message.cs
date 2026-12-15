namespace Eindproject.Models;

public class Message
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    public int SenderId { get; set; }

    public string Body { get; set; } = string.Empty;

    public decimal? OfferAmount { get; set; }

    public bool IsRead { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public Conversation? Conversation { get; set; }

    public User? Sender { get; set; }
}

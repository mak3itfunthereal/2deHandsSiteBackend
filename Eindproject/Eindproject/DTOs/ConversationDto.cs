namespace Eindproject.DTOs;

public class ConversationDto
{
    public string Id { get; set; } = string.Empty;
    public int? ProductId { get; set; }
    public string? ProductTitle { get; set; }
    public string? ProductImage { get; set; }
    public string? ProductPrice { get; set; }
    public string Initials { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Msg { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public int Unread { get; set; }
    public bool IsSeller { get; set; }
    public decimal? AcceptedPrice { get; set; }
    public string OfferStatus { get; set; } = "none";
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class ChatMessageDto
{
    public string Id { get; set; } = string.Empty;
    public string Sender { get; set; } = "me";
    public string Text { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public decimal? OfferAmount { get; set; }
}

public class CreateConversationRequestDto
{
    public int ListingId { get; set; }
    public string? InitialMessage { get; set; }
    public decimal? OfferAmount { get; set; }
}

public class SendMessageRequestDto
{
    public string Text { get; set; } = string.Empty;
    public string? Sender { get; set; }
    public decimal? OfferAmount { get; set; }
}

public class UpdateOfferStatusRequestDto
{
    public string Status { get; set; } = "accepted";
    public decimal? Amount { get; set; }
}

namespace Eindproject.Models;

public class Order
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int BuyerId { get; set; }

    public string Status { get; set; } = "pending";
}
    public decimal AgreedPrice { get; set; }

    public decimal BuyerProtectionFee { get; set; } = 0.99m;

    public decimal ShippingCost { get; set; }

    public string DeliveryMethod { get; set; } = "pickup";

    public string? ShippingCarrier { get; set; }

    public string? TrackingCode { get; set; }

    public string? ShippingAddress { get; set; }

    public string Status { get; set; } = "pending_payment";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Listing? Listing { get; set; }

    public User? Buyer { get; set; }
}

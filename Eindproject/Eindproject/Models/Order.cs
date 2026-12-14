namespace Eindproject.Models;

public class Order
{
    public int Id { get; set; }

    public int ListingId { get; set; }

    public int BuyerId { get; set; }

    public string Status { get; set; } = "pending";
}
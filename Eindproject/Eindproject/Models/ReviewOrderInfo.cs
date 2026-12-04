namespace Eindproject.Models;

/// <summary>The order data needed to decide whether a buyer may review the seller.</summary>
public class ReviewOrderInfo
{
    public int BuyerId { get; set; }

    public int SellerId { get; set; }

    public string Status { get; set; } = string.Empty;
}

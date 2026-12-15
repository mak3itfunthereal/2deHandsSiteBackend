namespace Eindproject.Models;

public class Listing
{
    public int Id { get; set; }

    public int SellerId { get; set; }

    public int CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal AskingPrice { get; set; }

    public decimal? MinBidPrice { get; set; }

    public bool AllowBidding { get; set; } = true;

    public bool AllowDirectBuy { get; set; } = true;

    public string ItemCondition { get; set; } = string.Empty;

    public string Status { get; set; } = "active";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public User? Seller { get; set; }

    public Category? Category { get; set; }

    public ICollection<ListingImage> Images { get; set; } = new List<ListingImage>();

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
}

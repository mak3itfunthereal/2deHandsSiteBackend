namespace Eindproject.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public int? SellerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public decimal PriceAmount { get; set; }
    public string City { get; set; } = string.Empty;
    public string Distance { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Thumbnail { get; set; } = string.Empty;
    public List<string> Images { get; set; } = new();
    public List<string> Thumbnails { get; set; } = new();
    public string Description { get; set; } = string.Empty;
    public bool Top { get; set; }
    public bool IsBoosted { get; set; }
    public double Lat { get; set; }
    public double Lon { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public string SellerInitials { get; set; } = string.Empty;
    public bool SellerVerified { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string AdStatus { get; set; } = "active";
    public DateTime? AuctionEndAt { get; set; }
    public bool AllowsShipping { get; set; } = true;
    public bool AllowsPickup { get; set; } = true;
    public bool AllowsOffers { get; set; } = true;
    public bool AllowsProtection { get; set; } = true;
    public List<BidDto> Bids { get; set; } = new();
}

public class BidDto
{
    public string Id { get; set; } = string.Empty;
    public string BidderName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Time { get; set; } = string.Empty;
    public string Status { get; set; } = "active";
    public bool OutbidNotificationSent { get; set; }
    public bool AutoBidTriggered { get; set; }
    public decimal? LeadingBidAmount { get; set; }
}

public class CreateBidRequestDto
{
    public decimal Amount { get; set; }
    public string? BidderName { get; set; }
    public decimal? MaxAmount { get; set; }
}

public class UpdateAuctionRequestDto
{
    public DateTime? AuctionEndAt { get; set; }
    public int? DurationHours { get; set; }
}

public class UpdateProductStatusRequestDto
{
    public string Status { get; set; } = string.Empty;
}

public class UpdateProductBoostRequestDto
{
    public bool Boosted { get; set; } = true;
}

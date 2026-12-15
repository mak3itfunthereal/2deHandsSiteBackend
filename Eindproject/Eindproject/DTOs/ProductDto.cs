namespace Eindproject.DTOs;

public class ProductDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Price { get; set; } = string.Empty;

    public decimal? PriceAmount { get; set; }

    public string City { get; set; } = string.Empty;

    public string Distance { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Image { get; set; } = string.Empty;

    public List<string> Images { get; set; } = [];

    public string? Description { get; set; }

    public bool? Top { get; set; }

    public string? TopUntil { get; set; }

    public double Lat { get; set; } = 52.0907;

    public double Lon { get; set; } = 5.1214;

    public string? SellerName { get; set; }

    public int? SellerId { get; set; }

    public string? SellerInitials { get; set; }

    public bool? SellerVerified { get; set; }

    public string? CreatedAt { get; set; }

    public bool? IsUserAd { get; set; }

    public string? AdStatus { get; set; }

    public bool? AllowsShipping { get; set; }

    public bool? AllowsPickup { get; set; }

    public bool? AllowsOffers { get; set; }

    public int? FavoritesCount { get; set; }

    public bool? AllowsProtection { get; set; }

    public List<ProductBidDto>? Bids { get; set; }
}

public class ProductBidDto
{
    public string Id { get; set; } = string.Empty;

    public string BidderName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Time { get; set; } = string.Empty;

    public string Status { get; set; } = "pending";
}

public class ProductFilterQuery
{
    public string? Q { get; set; }

    public string? Category { get; set; }

    public string? City { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public string? State { get; set; }
}

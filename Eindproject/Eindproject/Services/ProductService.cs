using System.Globalization;
using System.Text.RegularExpressions;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;

namespace Eindproject.Services;

public partial class ProductService(
    IProductRepository productRepository,
    IWebHostEnvironment environment) : IProductService
{
    private static readonly Dictionary<string, string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif"
    };

    public async Task<List<ProductDto>> GetAllAsync(ProductFilterQuery filter, int? currentUserId)
    {
        var listings = await productRepository.GetAllAsync(filter);
        return listings.Select(l => ToDto(l, currentUserId)).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int id, int? currentUserId)
    {
        var listing = await productRepository.GetByIdAsync(id);
        return listing is null ? null : ToDto(listing, currentUserId);
    }

    public async Task<(ProductDto? Product, string? Error)> CreateAsync(ProductDto request, int sellerId)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return (null, "Title is required.");
        }

        var category = await productRepository.ResolveCategoryAsync(request.Category);
        if (category is null)
        {
            return (null, "No categories are configured.");
        }

        var price = ResolvePrice(request.PriceAmount, request.Price);
        if (price is null || price < 0)
        {
            return (null, "A valid price is required.");
        }

        var now = DateTime.UtcNow;
        var imageUrls = await PersistImagesAsync(GetRequestedImages(request));

        var listing = new Listing
        {
            SellerId = sellerId,
            CategoryId = category.Id,
            Title = Truncate(request.Title.Trim(), 150),
            Description = request.Description?.Trim() ?? string.Empty,
            AskingPrice = price.Value,
            AllowBidding = request.AllowsOffers ?? true,
            AllowDirectBuy = request.AllowsProtection ?? true,
            ItemCondition = Truncate(string.IsNullOrWhiteSpace(request.State) ? "Used" : request.State.Trim(), 20),
            Status = NormalizeStatus(request.AdStatus),
            CreatedAt = now,
            UpdatedAt = now,
            Images = imageUrls.Select((url, index) => new ListingImage
            {
                ImageUrl = url,
                DisplayOrder = index
            }).ToList()
        };

        var created = await productRepository.CreateAsync(listing);
        return (ToDto(created, sellerId), null);
    }

    public async Task<(ProductDto? Product, int StatusCode, string? Error)> UpdateAsync(int id, ProductDto request, int userId)
    {
        var existing = await productRepository.GetByIdAsync(id);
        if (existing is null)
        {
            return (null, StatusCodes.Status404NotFound, "Listing not found.");
        }

        if (existing.SellerId != userId)
        {
            return (null, StatusCodes.Status403Forbidden, "You can only edit your own listings.");
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            existing.Title = Truncate(request.Title.Trim(), 150);
        }

        if (request.Description is not null)
        {
            existing.Description = request.Description.Trim();
        }

        var price = ResolvePrice(request.PriceAmount, request.Price);
        if (price.HasValue && price.Value >= 0)
        {
            existing.AskingPrice = price.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var category = await productRepository.ResolveCategoryAsync(request.Category);
            if (category is not null)
            {
                existing.CategoryId = category.Id;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.State))
        {
            existing.ItemCondition = Truncate(request.State.Trim(), 20);
        }

        if (!string.IsNullOrWhiteSpace(request.AdStatus))
        {
            existing.Status = NormalizeStatus(request.AdStatus);
        }

        if (request.AllowsOffers.HasValue)
        {
            existing.AllowBidding = request.AllowsOffers.Value;
        }

        if (request.AllowsProtection.HasValue)
        {
            existing.AllowDirectBuy = request.AllowsProtection.Value;
        }

        existing.UpdatedAt = DateTime.UtcNow;

        var requestedImages = GetRequestedImages(request);
        List<string>? updatedImages = requestedImages.Count > 0
            ? await PersistImagesAsync(requestedImages)
            : null;

        await productRepository.UpdateAsync(existing, updatedImages);

        var reloaded = await productRepository.GetByIdAsync(id);
        return (ToDto(reloaded!, userId), StatusCodes.Status200OK, null);
    }

    public async Task<(bool Deleted, int StatusCode)> DeleteAsync(int id, int userId)
    {
        var existing = await productRepository.GetByIdAsync(id);
        if (existing is null)
        {
            return (false, StatusCodes.Status404NotFound);
        }

        if (existing.SellerId != userId)
        {
            return (false, StatusCodes.Status403Forbidden);
        }

        var deleted = await productRepository.DeleteAsync(id);
        return (deleted, deleted ? StatusCodes.Status200OK : StatusCodes.Status404NotFound);
    }

    private static List<string> GetRequestedImages(ProductDto request)
    {
        if (request.Images is { Count: > 0 })
        {
            return request.Images.Where(img => !string.IsNullOrWhiteSpace(img)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.Image))
        {
            return [request.Image];
        }

        return [];
    }

    private async Task<List<string>> PersistImagesAsync(List<string> rawImages)
    {
        var result = new List<string>(rawImages.Count);
        var uploadDir = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "listings");

        foreach (var raw in rawImages)
        {
            var trimmed = raw.Trim();
            var match = DataUriRegex().Match(trimmed);
            if (match.Success)
            {
                var mimeType = match.Groups["mime"].Value;
                if (!AllowedImageExtensions.TryGetValue(mimeType, out var ext))
                {
                    ext = ".jpg";
                }

                Directory.CreateDirectory(uploadDir);
                var fileName = $"{Guid.NewGuid():N}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);
                var bytes = Convert.FromBase64String(match.Groups["data"].Value);
                await File.WriteAllBytesAsync(filePath, bytes);
                result.Add($"/api/uploads/listings/{fileName}");
            }
            else if (trimmed.Length <= 500)
            {
                result.Add(trimmed);
            }
        }

        return result;
    }

    private static decimal? ResolvePrice(decimal? priceAmount, string? priceText)
    {
        if (priceAmount.HasValue)
        {
            return priceAmount.Value;
        }

        if (string.IsNullOrWhiteSpace(priceText))
        {
            return null;
        }

        var cleaned = priceText
            .Replace("€", string.Empty)
            .Replace(" ", string.Empty)
            .Replace(",", ".")
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static string FormatPrice(decimal amount)
    {
        return amount % 1 == 0
            ? $"€ {(int)amount}"
            : $"€ {amount.ToString("0.00", CultureInfo.InvariantCulture)}";
    }

    private static string NormalizeStatus(string? status)
    {
        var normalized = status?.Trim().ToLowerInvariant();
        return normalized is "active" or "reserved" or "sold" ? normalized : "active";
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "VK";
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
    }

    private static string FormatRelativeDate(DateTime utcDate)
    {
        var date = DateTime.SpecifyKind(utcDate, DateTimeKind.Utc);
        var age = DateTime.UtcNow - date;
        if (age.TotalMinutes < 60) return "Just now";
        if (date.Date == DateTime.UtcNow.Date) return "Today";
        if (date.Date == DateTime.UtcNow.Date.AddDays(-1)) return "Yesterday";
        return date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    }

    private static ProductDto ToDto(Listing listing, int? currentUserId)
    {
        var orderedImages = listing.Images
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Id)
            .Select(i => i.ImageUrl)
            .ToList();

        var sellerName = listing.Seller?.Username ?? "Seller";

        return new ProductDto
        {
            Id = listing.Id,
            Title = listing.Title,
            Price = FormatPrice(listing.AskingPrice),
            PriceAmount = listing.AskingPrice,
            City = listing.Seller?.Profile?.City ?? string.Empty,
            Distance = string.Empty,
            State = listing.ItemCondition,
            Category = listing.Category?.Name ?? string.Empty,
            Image = orderedImages.FirstOrDefault() ?? string.Empty,
            Images = orderedImages,
            Description = listing.Description,
            Lat = 52.0907,
            Lon = 5.1214,
            SellerName = sellerName,
            SellerId = listing.SellerId,
            SellerInitials = GetInitials(sellerName),
            SellerVerified = listing.Seller?.IsVerified ?? false,
            CreatedAt = FormatRelativeDate(listing.CreatedAt),
            IsUserAd = currentUserId.HasValue && listing.SellerId == currentUserId.Value,
            AdStatus = NormalizeStatus(listing.Status),
            AllowsShipping = true,
            AllowsPickup = true,
            AllowsOffers = listing.AllowBidding,
            AllowsProtection = listing.AllowDirectBuy,
            FavoritesCount = listing.Favorites.Count,
            Bids = listing.Bids
                .OrderByDescending(b => b.Amount)
                .Select(b => new ProductBidDto
                {
                    Id = b.Id.ToString(CultureInfo.InvariantCulture),
                    BidderName = b.Bidder?.Username ?? "Buyer",
                    Amount = b.Amount,
                    Time = FormatRelativeDate(b.CreatedAt),
                    Status = b.Status
                })
                .ToList()
        };
    }

    [GeneratedRegex(@"^data:(?<mime>image\/[a-zA-Z0-9.+-]+);base64,(?<data>.+)$", RegexOptions.Singleline)]
    private static partial Regex DataUriRegex();
}

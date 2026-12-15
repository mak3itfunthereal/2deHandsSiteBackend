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
public class ProductService(
    IProductRepository productRepository,
    IImageStorageService imageStorageService,
    IListingBoostStore listingBoostStore,
    IOutbidNotificationService outbidNotificationService,
    IAuctionStore? auctionStore = null)
    : IProductService
{
    private static readonly Dictionary<string, (double Lat, double Lon)> CityCoordinates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Utrecht"] = (52.0907, 5.1214),
        ["Amsterdam"] = (52.3676, 4.9041),
        ["Haarlem"] = (52.3874, 4.6462),
        ["Rotterdam"] = (51.9244, 4.4777),
        ["Amersfoort"] = (52.1561, 5.3878),
        ["Leiden"] = (52.1601, 4.4970),
        ["Delft"] = (52.0116, 4.3571),
        ["City 1"] = (52.0907, 5.1214),
        ["City 2"] = (52.3676, 4.9041),
        ["City 3"] = (51.9244, 4.4777),
        ["City 4"] = (52.0705, 4.3007)
    };

    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "active",
        "reserved",
        "sold",
        "draft",
        "archived"
    };

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(
        string? query = null,
        string? category = null,
        string? city = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? state = null,
        string? status = null,
        string? sort = null,
        CancellationToken cancellationToken = default)
    {
        await productRepository.EnsureSeedDataAsync(cancellationToken);

        var dbCondition = string.IsNullOrWhiteSpace(state) ? null : NormalizeConditionToDb(state);
        var dbStatus = string.IsNullOrWhiteSpace(status) ? null : NormalizeStatusToDb(status);

        var listings = await productRepository.GetAllAsync(
            query,
            category,
            minPrice,
            maxPrice,
            dbCondition,
            dbStatus,
            cancellationToken);

        var profiles = await productRepository.GetSellerProfilesAsync(
            listings.Select(l => l.SellerId),
            cancellationToken);

        var mapped = listings
            .Select(l => MapToDto(l, profiles.GetValueOrDefault(l.SellerId)))
            .ToList();

        if (!string.IsNullOrWhiteSpace(city))
        {
            var cityFilter = city.Trim();
            mapped = mapped
                .Where(p => p.City.Contains(cityFilter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return ApplyPrioritySort(mapped, sort);
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await productRepository.EnsureSeedDataAsync(cancellationToken);

        var listing = await productRepository.GetByIdAsync(id, cancellationToken: cancellationToken);
        if (listing is null)
        {
            return null;
        }

        var profiles = await productRepository.GetSellerProfilesAsync([listing.SellerId], cancellationToken);
        return MapToDto(listing, profiles.GetValueOrDefault(listing.SellerId));
    }

    public async Task<ProductDto> CreateProductAsync(
        ProductDto input,
        int? sellerId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.PriceAmount < 0)
        {
            throw new ArgumentException("Price cannot be negative.", nameof(input));
        }

        var title = string.IsNullOrWhiteSpace(input.Title) ? "Second-hand item" : input.Title.Trim();
        if (title.Length > 150) title = title[..150];

        var resolvedSellerId = await productRepository.ResolveSellerIdAsync(
            sellerId ?? input.SellerId,
            cancellationToken);
        var category = await productRepository.ResolveOrCreateCategoryAsync(
            input.Category,
            cancellationToken);

        var rawImages = CollectInputImages(input);
        var resolvedImages = await PersistAndNormalizeImagesAsync(rawImages, input.Id, cancellationToken);

        var amount = ResolvePriceAmount(input);
        var now = DateTime.UtcNow;

        var listing = new Listing
        {
            SellerId = resolvedSellerId,
            CategoryId = category.Id,
            Title = title,
            Description = string.IsNullOrWhiteSpace(input.Description)
                ? title
                : input.Description.Trim(),
            AskingPrice = amount,
            AllowBidding = input.AllowsOffers,
            AllowDirectBuy = true,
            ItemCondition = NormalizeConditionToDb(input.State),
            Status = NormalizeStatusToDb(input.AdStatus),
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await productRepository.CreateAsync(listing, resolvedImages, cancellationToken);
        if (input.Top || input.IsBoosted)
        {
            listingBoostStore.SetBoosted(created.Id, true);
        }
        if (input.AuctionEndAt.HasValue)
        {
            auctionStore?.SetAuctionEndAt(created.Id, input.AuctionEndAt.Value);
        }

        var profiles = await productRepository.GetSellerProfilesAsync([created.SellerId], cancellationToken);
        return MapToDto(created, profiles.GetValueOrDefault(created.SellerId), input.City, input.Lat, input.Lon);
    }

    public async Task<ProductDto?> UpdateProductAsync(
        int id,
        ProductDto input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        Category? resolvedCategory = null;
        if (!string.IsNullOrWhiteSpace(input.Category))
        {
            resolvedCategory = await productRepository.ResolveOrCreateCategoryAsync(input.Category, cancellationToken);
        }

        IReadOnlyList<string>? normalizedImages = null;
        if ((input.Images is not null && input.Images.Count > 0) || !string.IsNullOrWhiteSpace(input.Image))
        {
            var rawImages = CollectInputImages(input);
            normalizedImages = await PersistAndNormalizeImagesAsync(rawImages, id, cancellationToken);
        }

        var updated = await productRepository.UpdateAsync(
            id,
            listing =>
            {
                if (!string.IsNullOrWhiteSpace(input.Title))
                {
                    var title = input.Title.Trim();
                    listing.Title = title.Length > 150 ? title[..150] : title;
                }
                if (input.Description is not null)
                {
                    listing.Description = input.Description.Trim();
                }
                var price = ResolvePriceAmount(input);
                if (price > 0)
                {
                    listing.AskingPrice = price;
                }
                if (!string.IsNullOrWhiteSpace(input.State))
                {
                    listing.ItemCondition = NormalizeConditionToDb(input.State);
                }
                if (!string.IsNullOrWhiteSpace(input.AdStatus))
                {
                    listing.Status = NormalizeStatusToDb(input.AdStatus);
                }
                if (resolvedCategory is not null)
                {
                    listing.CategoryId = resolvedCategory.Id;
                }
                listing.AllowBidding = input.AllowsOffers;
            },
            normalizedImages,
            cancellationToken);

        if (updated is null)
        {
            return null;
        }

        if (input.Top || input.IsBoosted)
        {
            listingBoostStore.SetBoosted(updated.Id, true);
        }
        if (input.AuctionEndAt.HasValue)
        {
            auctionStore?.SetAuctionEndAt(updated.Id, input.AuctionEndAt.Value);
        }

        var profiles = await productRepository.GetSellerProfilesAsync([updated.SellerId], cancellationToken);
        return MapToDto(updated, profiles.GetValueOrDefault(updated.SellerId), input.City, input.Lat, input.Lon);
    }

    public async Task<ProductDto?> MarkAsSoldAsync(int id, CancellationToken cancellationToken = default)
    {
        return await UpdateStatusAsync(id, "sold", cancellationToken);
    }

    public async Task<ProductDto?> UpdateStatusAsync(
        int id,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("Status is required.", nameof(status));
        }

        var normalized = status.Trim().ToLowerInvariant();
        if (!AllowedStatuses.Contains(normalized))
        {
            throw new ArgumentException(
                $"Invalid status '{status}'. Allowed values: active, reserved, sold, draft, archived.",
                nameof(status));
        }

        var updated = await productRepository.UpdateStatusAsync(id, normalized, cancellationToken);
        if (updated is null)
        {
            return null;
        }

        var profiles = await productRepository.GetSellerProfilesAsync([updated.SellerId], cancellationToken);
        return MapToDto(updated, profiles.GetValueOrDefault(updated.SellerId));
    }

    public async Task<ProductDto?> SetBoostStatusAsync(
        int id,
        bool boosted,
        CancellationToken cancellationToken = default)
    {
        var listing = await productRepository.GetByIdAsync(id, cancellationToken: cancellationToken);
        if (listing is null)
        {
            return null;
        }

        listingBoostStore.SetBoosted(id, boosted);

        var profiles = await productRepository.GetSellerProfilesAsync([listing.SellerId], cancellationToken);
        return MapToDto(listing, profiles.GetValueOrDefault(listing.SellerId));
    }

    public async Task<ProductDto?> SetAuctionEndAtAsync(
        int id,
        DateTime? auctionEndAt,
        int? durationHours = null,
        CancellationToken cancellationToken = default)
    {
        var listing = await productRepository.GetByIdAsync(id, cancellationToken: cancellationToken);
        if (listing is null)
        {
            return null;
        }

        var resolvedEndAt = auctionEndAt
            ?? (durationHours is > 0 ? DateTime.UtcNow.AddHours(durationHours.Value) : null);

        auctionStore?.SetAuctionEndAt(id, resolvedEndAt);

        var profiles = await productRepository.GetSellerProfilesAsync([listing.SellerId], cancellationToken);
        return MapToDto(listing, profiles.GetValueOrDefault(listing.SellerId));
    }

    public Task<bool> SoftDeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        return productRepository.SoftDeleteAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteProductAsync(
        int id,
        bool permanent = false,
        CancellationToken cancellationToken = default)
    {
        if (!permanent)
        {
            return await SoftDeleteProductAsync(id, cancellationToken);
        }

        var deletedImages = await productRepository.DeleteAsync(id, cancellationToken);
        if (deletedImages is null)
        {
            return false;
        }

        foreach (var imageUrl in deletedImages)
        {
            imageStorageService.DeleteImageByUrl(imageUrl);
        }

        listingBoostStore.SetBoosted(id, false);
        auctionStore?.RemoveAuction(id);
        return true;
    }

    public async Task<BidDto?> AddBidAsync(
        int listingId,
        decimal amount,
        int? bidderId = null,
        CancellationToken cancellationToken = default,
        decimal? maxAmount = null)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Bid amount must be greater than zero.", nameof(amount));
        }

        if (maxAmount.HasValue && maxAmount.Value < amount)
        {
            throw new ArgumentException("Maximum auto-bid limit cannot be lower than your bid amount.", nameof(maxAmount));
        }

        await productRepository.EnsureSeedDataAsync(cancellationToken);

        var listing = await productRepository.GetByIdAsync(listingId, cancellationToken: cancellationToken);
        if (listing is null)
        {
            return null;
        }

        if (string.Equals(listing.Status, "sold", StringComparison.OrdinalIgnoreCase) ||
            !listing.AllowBidding ||
            auctionStore?.IsExpired(listingId) == true)
        {
            throw new InvalidOperationException("Bidding is closed for this listing.");
        }

        var previousTopBid = listing.Bids
            .Where(b => string.Equals(b.Status, "active", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(b => b.Amount)
            .ThenBy(b => b.CreatedAt)
            .FirstOrDefault();

        var resolvedBidderId = await productRepository.ResolveSellerIdAsync(bidderId, cancellationToken);
        var defenderProxy = auctionStore?.GetTopProxyExcept(listingId, resolvedBidderId);
        var challengerMax = maxAmount.HasValue && maxAmount.Value > amount ? maxAmount.Value : amount;

        if (maxAmount.HasValue && maxAmount.Value > amount)
        {
            auctionStore?.SetProxyMaxBid(listingId, resolvedBidderId, maxAmount.Value, DateTime.UtcNow);
        }

        var autoTriggered = false;
        var bidAmountToPlace = amount;

        // If challenger's proxy max outbids the defending proxy, advance by minimum step above defender's max
        if (defenderProxy is not null &&
            challengerMax > defenderProxy.MaxAmount &&
            amount <= defenderProxy.MaxAmount)
        {
            bidAmountToPlace = AutoBidCalculator.CalculateAutoRaiseAmount(defenderProxy.MaxAmount, challengerMax) ?? challengerMax;
            autoTriggered = true;
        }

        var created = await productRepository.AddBidAsync(listingId, resolvedBidderId, bidAmountToPlace, cancellationToken);
        if (created is null)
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
        var leadingAmount = Math.Max(bidAmountToPlace, previousTopBid?.Amount ?? 0m);
        var outbidNotified = false;

        // If existing proxy can defend or retake the lead up to its ceiling, auto-raise by smallest step
        if (defenderProxy is not null &&
            defenderProxy.MaxAmount >= bidAmountToPlace &&
            defenderProxy.MaxAmount >= challengerMax)
        {
            var challengerCeiling = Math.Max(bidAmountToPlace, challengerMax);
            var defenderBidAmount = challengerCeiling < defenderProxy.MaxAmount
                ? AutoBidCalculator.CalculateAutoRaiseAmount(challengerCeiling, defenderProxy.MaxAmount) ?? defenderProxy.MaxAmount
                : defenderProxy.MaxAmount;

            var shouldRaise = defenderBidAmount > leadingAmount || previousTopBid?.BidderId != defenderProxy.BidderId;
            if (shouldRaise)
            {
                if (challengerCeiling > bidAmountToPlace)
                {
                    await productRepository.AddBidAsync(listingId, resolvedBidderId, challengerCeiling, cancellationToken);
                }

                await productRepository.AddBidAsync(listingId, defenderProxy.BidderId, defenderBidAmount, cancellationToken);
                leadingAmount = defenderBidAmount;
                autoTriggered = true;

                // Notify challenger that the defending proxy kept the lead
                outbidNotified = await outbidNotificationService.NotifyIfOutbidAsync(
                    listing,
                    created,
                    defenderBidAmount,
                    defenderProxy.BidderId,
                    cancellationToken);
            }
        }
        else
        {
            outbidNotified = await outbidNotificationService.NotifyIfOutbidAsync(
                listing,
                previousTopBid,
                bidAmountToPlace,
                resolvedBidderId,
                cancellationToken);
        }

        return new BidDto
        {
            Id = created.Id.ToString(),
            BidderName = created.Bidder?.Username ?? "You",
            Amount = created.Amount,
            Time = FormatRelativeTime(created.CreatedAt),
            Status = created.Status,
            OutbidNotificationSent = outbidNotified,
            AutoBidTriggered = autoTriggered,
            LeadingBidAmount = leadingAmount
        };
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        await productRepository.EnsureSeedDataAsync(cancellationToken);
        var categories = await productRepository.GetCategoriesAsync(cancellationToken);
        return categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            ParentId = c.ParentId,
            Name = c.Name,
            Slug = c.Slug
        }).ToList();
    }

    private async Task<List<string>> PersistAndNormalizeImagesAsync(
        List<string> rawImages,
        int listingHintId,
        CancellationToken cancellationToken)
    {
        var result = new List<string>();

        foreach (var item in rawImages.Take(10))
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            var trimmed = item.Trim();

            if (trimmed.Contains(".."))
            {
                throw new ImageValidationException("Invalid image path.");
            }

            // Convert raw data URLs (e.g. from offline/legacy callers) into compressed WebP server files + thumbnails
            if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                if (trimmed.StartsWith("data:image/svg+xml", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var stored = await imageStorageService.SaveDataUrlAsync(trimmed, cancellationToken);
                result.Add(stored.Url);
                continue;
            }

            if (trimmed.Length > 500)
            {
                throw new ImageValidationException("Image URL exceeds maximum length of 500 characters.");
            }

            result.Add(trimmed);
        }

        if (result.Count == 0)
        {
            var seed = listingHintId > 0 ? listingHintId : Random.Shared.Next(1, 1000);
            result.Add($"https://picsum.photos/seed/bidzaar-{seed}/800/600.webp");
        }

        return result;
    }

    private static List<string> CollectInputImages(ProductDto input)
    {
        var list = new List<string>();
        if (input.Images is not null)
        {
            foreach (var img in input.Images)
            {
                if (!string.IsNullOrWhiteSpace(img) && !list.Contains(img))
                {
                    list.Add(img);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(input.Image) && !list.Contains(input.Image))
        {
            list.Insert(0, input.Image);
        }

        return list;
    }

    private ProductDto MapToDto(
        Listing listing,
        UserProfile? profile,
        string? cityOverride = null,
        double? latOverride = null,
        double? lonOverride = null)
    {
        var orderedImages = listing.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => i.ImageUrl)
            .ToList();

        var mainImage = orderedImages.FirstOrDefault()
            ?? $"https://picsum.photos/seed/bidzaar-{listing.Id}/600/450.webp";
        if (orderedImages.Count == 0)
        {
            orderedImages.Add(mainImage);
        }

        var thumbnails = orderedImages
            .Select(imageStorageService.GetThumbnailUrl)
            .ToList();
        var mainThumbnail = thumbnails.FirstOrDefault() ?? mainImage;

        var city = !string.IsNullOrWhiteSpace(cityOverride)
            ? cityOverride.Trim()
            : !string.IsNullOrWhiteSpace(profile?.City)
                ? profile.City!
                : "Utrecht";

        var coords = ResolveCoordinates(city, latOverride, lonOverride);
        var sellerName = string.IsNullOrWhiteSpace(listing.Seller?.Username)
            ? "Seller"
            : listing.Seller.Username;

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
            SellerId = listing.SellerId,
            Title = listing.Title,
            Price = FormatPrice(listing.AskingPrice),
            PriceAmount = listing.AskingPrice,
            City = city,
            Distance = "0 km",
            State = MapConditionFromDb(listing.ItemCondition),
            Category = listing.Category?.Name ?? "Category 1",
            Image = mainImage,
            Thumbnail = mainThumbnail,
            Images = orderedImages,
            Thumbnails = thumbnails,
            Description = listing.Description,
            Top = listingBoostStore.IsBoosted(listing.Id),
            IsBoosted = listingBoostStore.IsBoosted(listing.Id),
            Lat = coords.Lat,
            Lon = coords.Lon,
            SellerName = sellerName,
            SellerInitials = BuildInitials(sellerName),
            SellerVerified = listing.Seller?.IsVerified ?? true,
            CreatedAt = FormatRelativeTime(listing.CreatedAt),
            AdStatus = listing.Status,
            AuctionEndAt = auctionStore?.GetAuctionEndAt(listing.Id),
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
            Bids = listing.Bids
                .OrderByDescending(b => b.Amount)
                .Select(b => new BidDto
                {
                    Id = b.Id.ToString(),
                    BidderName = b.Bidder?.Username ?? "Buyer",
                    Amount = b.Amount,
                    Time = FormatRelativeTime(b.CreatedAt),
                    Status = b.Status
                })
                .ToList()
        };
    }

    [GeneratedRegex(@"^data:(?<mime>image\/[a-zA-Z0-9.+-]+);base64,(?<data>.+)$", RegexOptions.Singleline)]
    private static partial Regex DataUriRegex();
    private static decimal ResolvePriceAmount(ProductDto input)
    {
        if (input.PriceAmount > 0)
        {
            return input.PriceAmount;
        }

        if (!string.IsNullOrWhiteSpace(input.Price))
        {
            var digits = new string(input.Price.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray())
                .Replace(',', '.');
            if (decimal.TryParse(digits, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed) &&
                parsed > 0)
            {
                return parsed;
            }
        }

        return 0m;
    }

    private static string FormatPrice(decimal amount)
    {
        return amount == Math.Truncate(amount)
            ? $"€ {(int)amount}"
            : $"€ {amount:0.00}";
    }

    private static string NormalizeConditionToDb(string? state)
    {
        if (string.IsNullOrWhiteSpace(state)) return "good";
        return state.Trim().ToLowerInvariant() switch
        {
            "new" => "new",
            "like new" or "like_new" => "like_new",
            "good" => "good",
            "used" or "fair" => "fair",
            "poor" => "poor",
            _ => "good"
        };
    }

    private static string MapConditionFromDb(string dbCondition)
    {
        return dbCondition.ToLowerInvariant() switch
        {
            "new" => "New",
            "like_new" => "Like new",
            "good" => "Good",
            "fair" or "poor" => "Used",
            _ => "Good"
        };
    }

    private static string NormalizeStatusToDb(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return "active";
        var normalized = status.Trim().ToLowerInvariant();
        return AllowedStatuses.Contains(normalized) ? normalized : "active";
    }

    private static (double Lat, double Lon) ResolveCoordinates(string city, double? latOverride, double? lonOverride)
    {
        if (latOverride.HasValue && lonOverride.HasValue &&
            Math.Abs(latOverride.Value) > 0.001 && Math.Abs(lonOverride.Value) > 0.001)
        {
            return (latOverride.Value, lonOverride.Value);
        }

        return CityCoordinates.TryGetValue(city, out var coords)
            ? coords
            : (52.0907, 5.1214);
    }

    private static string BuildInitials(string name)
    {
        var parts = name.Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        }
        return name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
    }

    private static string FormatRelativeTime(DateTime utcTime)
    {
        var age = DateTime.UtcNow - DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);
        if (age.TotalMinutes < 5) return "Just now";
        if (age.TotalHours < 1) return $"{Math.Max(1, (int)age.TotalMinutes)} min ago";
        if (age.TotalHours < 24) return age.TotalHours < 6 ? "Today" : $"{(int)age.TotalHours} hours ago";
        if (age.TotalDays < 2) return "Yesterday";
        if (age.TotalDays < 7) return $"{(int)age.TotalDays} days ago";
        return utcTime.ToString("dd MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static List<ProductDto> ApplyPrioritySort(IEnumerable<ProductDto> items, string? sort)
    {
        var prioritized = items.OrderByDescending(p => p.Top || p.IsBoosted);

        return sort?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => prioritized.ThenBy(p => p.PriceAmount).ThenByDescending(p => p.Id).ToList(),
            "price_desc" => prioritized.ThenByDescending(p => p.PriceAmount).ThenByDescending(p => p.Id).ToList(),
            _ => prioritized.ThenByDescending(p => p.Id).ToList()
        };
    }
}

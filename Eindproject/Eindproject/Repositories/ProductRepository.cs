using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Repositories;

public class ProductRepository(ApplicationDbContext context) : IProductRepository
{
    private IQueryable<Listing> QueryWithDetails() =>
        context.Listings
            .Include(l => l.Category)
            .Include(l => l.Seller)
                .ThenInclude(s => s!.Profile)
            .Include(l => l.Images)
            .Include(l => l.Bids)
                .ThenInclude(b => b.Bidder)
            .Include(l => l.Favorites);

    public async Task<List<Listing>> GetAllAsync(ProductFilterQuery filter)
    {
        var query = QueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var term = filter.Q.Trim().ToLower();
            query = query.Where(l =>
                l.Title.ToLower().Contains(term) ||
                l.Description.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var cat = filter.Category.Trim().ToLower();
            query = query.Where(l =>
                l.Category != null &&
                (l.Category.Name.ToLower() == cat || l.Category.Slug.ToLower() == cat));
        }

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim().ToLower();
            query = query.Where(l =>
                l.Seller != null &&
                l.Seller.Profile != null &&
                l.Seller.Profile.City != null &&
                l.Seller.Profile.City.ToLower() == city);
        }

        if (!string.IsNullOrWhiteSpace(filter.State))
        {
            var state = filter.State.Trim().ToLower();
            query = query.Where(l => l.ItemCondition.ToLower() == state);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(l => l.AskingPrice >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(l => l.AskingPrice <= filter.MaxPrice.Value);
        }

        return await query
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task<Listing?> GetByIdAsync(int id)
    {
        return await QueryWithDetails()
            .SingleOrDefaultAsync(l => l.Id == id);
    }

    public async Task<Category?> ResolveCategoryAsync(string? categoryNameOrSlug)
    {
        if (!string.IsNullOrWhiteSpace(categoryNameOrSlug))
        {
            var normalized = categoryNameOrSlug.Trim().ToLower();
            var match = await context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Name.ToLower() == normalized || c.Slug.ToLower() == normalized);
            if (match is not null)
            {
                return match;
            }
        }

        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<Listing> CreateAsync(Listing listing)
    {
        context.Listings.Add(listing);
        await context.SaveChangesAsync();

        return (await GetByIdAsync(listing.Id))!;
    }

    public async Task UpdateAsync(Listing listing, List<string>? newImageUrls)
    {
        if (newImageUrls is not null)
        {
            var existingImages = context.ListingImages.Where(i => i.ListingId == listing.Id);
            context.ListingImages.RemoveRange(existingImages);

            for (var i = 0; i < newImageUrls.Count; i++)
            {
                context.ListingImages.Add(new ListingImage
                {
                    ListingId = listing.Id,
                    ImageUrl = newImageUrls[i],
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    private static readonly (string Name, string Slug)[] DefaultCategories =
    [
        ("Category 1", "category-1"),
        ("Category 2", "category-2"),
        ("Category 3", "category-3"),
        ("Category 4", "category-4"),
        ("Category 5", "category-5"),
        ("Category 6", "category-6"),
        ("Category 7", "category-7"),
        ("Category 8", "category-8")
    ];

    public async Task EnsureSeedDataAsync(CancellationToken cancellationToken = default)
    {
        if (await context.Categories.AnyAsync(cancellationToken) &&
            await context.Listings.AnyAsync(cancellationToken))
        {
            return;
        }

        await SeedLock.WaitAsync(cancellationToken);
        try
        {
            if (!await context.Categories.AnyAsync(cancellationToken))
            {
                foreach (var (name, slug) in DefaultCategories)
                {
                    context.Categories.Add(new Category { Name = name, Slug = slug });
                }
                await context.SaveChangesAsync(cancellationToken);
            }

            if (!await context.Listings.AnyAsync(cancellationToken))
            {
                var firstSellerId = await context.Users
                    .AsNoTracking()
                    .OrderBy(u => u.Id)
                    .Select(u => u.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (firstSellerId > 0)
                {
                    var categories = await context.Categories
                        .AsNoTracking()
                        .OrderBy(c => c.Id)
                        .ToListAsync(cancellationToken);

                    if (categories.Count > 0)
                    {
                        var catByName = categories.ToDictionary(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);
                        int CatId(string name) => catByName.TryGetValue(name, out var id) ? id : categories[0].Id;
                        var now = DateTime.UtcNow;

                        var seedListings = new List<Listing>
                        {
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 1"),
                                Title = "Vintage Gazelle City Bike",
                                Description = "Vintage city bike in excellent condition with 3 gears and working lights.",
                                AskingPrice = 150m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "like_new",
                                Status = "active",
                                CreatedAt = now.AddHours(-4),
                                UpdatedAt = now.AddHours(-4),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1485965120184-e220f721d03e?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 },
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1532298229144-0ec0c57515c7?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 1 }
                                ],
                                Bids =
                                [
                                    new Bid { BidderId = firstSellerId, Amount = 135m, Status = "active", CreatedAt = now.AddHours(-1) },
                                    new Bid { BidderId = firstSellerId, Amount = 120m, Status = "active", CreatedAt = now.AddHours(-3) }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 2"),
                                Title = "Canon Vintage 35mm Camera",
                                Description = "Classic analogue camera with 50mm f/1.8 lens. Tested and working.",
                                AskingPrice = 85m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "fair",
                                Status = "active",
                                CreatedAt = now.AddDays(-1),
                                UpdatedAt = now.AddDays(-1),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1516035069371-29a1b244cc32?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ],
                                Bids =
                                [
                                    new Bid { BidderId = firstSellerId, Amount = 75m, Status = "active", CreatedAt = now.AddHours(-18) }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 3"),
                                Title = "Mid-Century Armchair",
                                Description = "Beautiful retro armchair with solid teak wood frame and grey fabric.",
                                AskingPrice = 220m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "new",
                                Status = "sold",
                                CreatedAt = now.AddDays(-2),
                                UpdatedAt = now.AddDays(-2),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1580481077197-76b611e9f196?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 },
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 1 }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 4"),
                                Title = "Nike Air Retro Sneakers (Size 43)",
                                Description = "Original red sneakers in good condition, only worn a few times.",
                                AskingPrice = 45m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "good",
                                Status = "active",
                                CreatedAt = now.AddHours(-6),
                                UpdatedAt = now.AddHours(-6),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1542291026-7eec264c27ff?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 1"),
                                Title = "Trek Road Bike 56cm",
                                Description = "Lightweight aluminium racing bike with Shimano gear set.",
                                AskingPrice = 310m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "like_new",
                                Status = "active",
                                CreatedAt = now.AddDays(-3),
                                UpdatedAt = now.AddDays(-3),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1532298229144-0ec0c57515c7?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 2"),
                                Title = "Apple iPhone 13 128GB",
                                Description = "Screen protector included, 88% battery health.",
                                AskingPrice = 60m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "fair",
                                Status = "active",
                                CreatedAt = now.AddDays(-7),
                                UpdatedAt = now.AddDays(-7),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1511707171634-5f897ff02aa9?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 3"),
                                Title = "Large Monstera Deliciosa Plant",
                                Description = "Healthy 1.2m houseplant with ceramic pot included.",
                                AskingPrice = 175m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "good",
                                Status = "active",
                                CreatedAt = now.AddHours(-5),
                                UpdatedAt = now.AddHours(-5),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1485955900006-10f4d324d411?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ]
                            },
                            new()
                            {
                                SellerId = firstSellerId,
                                CategoryId = CatId("Category 4"),
                                Title = "Modern Minimalist Floor Lamp",
                                Description = "Matte black standing lamp, includes warm LED bulb.",
                                AskingPrice = 25m,
                                AllowBidding = true,
                                AllowDirectBuy = true,
                                ItemCondition = "good",
                                Status = "active",
                                CreatedAt = now.AddHours(-2),
                                UpdatedAt = now.AddHours(-2),
                                Images =
                                [
                                    new ListingImage { ImageUrl = "https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=800&h=600&q=80", DisplayOrder = 0 }
                                ]
                            }
                        };

                        context.Listings.AddRange(seedListings);
                        await context.SaveChangesAsync(cancellationToken);
                    }
                }
            }
        }
        finally
        {
            SeedLock.Release();
        }
    }

    public async Task<IReadOnlyList<Listing>> GetAllAsync(
        string? query = null,
        string? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? condition = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var listingsQuery = context.Listings
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Seller)
            .Include(l => l.Images)
            .Include(l => l.Bids)
                .ThenInclude(b => b.Bidder)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            listingsQuery = listingsQuery.Where(l =>
                l.Title.Contains(term) || l.Description.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim();
            listingsQuery = listingsQuery.Where(l =>
                l.Category != null &&
                (l.Category.Name == cat || l.Category.Slug == cat));
        }

        if (minPrice.HasValue)
        {
            listingsQuery = listingsQuery.Where(l => l.AskingPrice >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            listingsQuery = listingsQuery.Where(l => l.AskingPrice <= maxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(condition))
        {
            listingsQuery = listingsQuery.Where(l => l.ItemCondition == condition);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            listingsQuery = listingsQuery.Where(l => l.Status == status);
        }
        else
        {
            listingsQuery = listingsQuery.Where(l => l.Status != "archived");
        }

        return await listingsQuery
            .OrderByDescending(l => l.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Listing?> GetByIdAsync(
        int id,
        bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var query = context.Listings
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Seller)
            .Include(l => l.Images)
            .Include(l => l.Bids)
                .ThenInclude(b => b.Bidder)
            .Where(l => l.Id == id);

        if (!includeArchived)
        {
            query = query.Where(l => l.Status != "archived");
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<int, UserProfile>> GetSellerProfilesAsync(
        IEnumerable<int> sellerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = sellerIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, UserProfile>();
        }

        return await context.UserProfiles
            .AsNoTracking()
            .Where(p => ids.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, cancellationToken);
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Category> ResolveOrCreateCategoryAsync(
        string? categoryName,
        CancellationToken cancellationToken = default)
    {
        var cleanName = string.IsNullOrWhiteSpace(categoryName) ? "Category 1" : categoryName.Trim();
        if (cleanName.Length > 100) cleanName = cleanName[..100];

        var slug = cleanName.ToLowerInvariant().Replace(' ', '-');

        var existing = await context.Categories
            .FirstOrDefaultAsync(c => c.Name == cleanName || c.Slug == slug, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var created = new Category { Name = cleanName, Slug = slug };
        context.Categories.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        return created;
    }

    public async Task<int> ResolveSellerIdAsync(
        int? preferredSellerId,
        CancellationToken cancellationToken = default)
    {
        if (preferredSellerId.HasValue && preferredSellerId.Value > 0)
        {
            var exists = await context.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == preferredSellerId.Value, cancellationToken);
            if (exists)
            {
                return preferredSellerId.Value;
            }
        }

        var fallbackId = await context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (fallbackId <= 0)
        {
            throw new InvalidOperationException("No users exist in the database to own this listing.");
        }

        return fallbackId;
    }

    public async Task<Listing> CreateAsync(
        Listing listing,
        IReadOnlyList<string> imageUrls,
        CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < imageUrls.Count; i++)
        {
            listing.Images.Add(new ListingImage
            {
                ImageUrl = imageUrls[i],
                DisplayOrder = i
            });
        }

        context.Listings.Add(listing);
        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(listing.Id, includeArchived: true, cancellationToken) ?? listing;
    }

    public async Task<Listing?> UpdateAsync(
        int id,
        Action<Listing> updateAction,
        IReadOnlyList<string>? imageUrls,
        CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .Include(l => l.Images)
            .FirstOrDefaultAsync(l => l.Id == id && l.Status != "archived", cancellationToken);

        if (listing is null)
        {
            return null;
        }

        updateAction(listing);
        listing.UpdatedAt = DateTime.UtcNow;

        if (imageUrls is not null)
        {
            context.ListingImages.RemoveRange(listing.Images);
            for (var i = 0; i < imageUrls.Count; i++)
            {
                listing.Images.Add(new ListingImage
                {
                    ListingId = listing.Id,
                    ImageUrl = imageUrls[i],
                    DisplayOrder = i
                });
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
        await context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(listing.Id, includeArchived: true, cancellationToken);
    }

    public async Task<Listing?> UpdateStatusAsync(
        int id,
        string status,
        CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .FirstOrDefaultAsync(l => l.Id == id && l.Status != "archived", cancellationToken);

        if (listing is null)
        {
            return null;
        }

        listing.Status = status;
        listing.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(listing.Id, includeArchived: true, cancellationToken);
    }

    public async Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .FirstOrDefaultAsync(l => l.Id == id && l.Status != "archived", cancellationToken);

        if (listing is null)
        {
            return false;
        }

        listing.Status = "archived";
        listing.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<string>?> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .Include(l => l.Images)
            .Include(l => l.Bids)
            .Include(l => l.Favorites)
            .SingleOrDefaultAsync(l => l.Id == id);

        if (listing is null)
        {
            return false;
        }

        context.ListingImages.RemoveRange(listing.Images);
        context.Bids.RemoveRange(listing.Bids);
        context.Favorites.RemoveRange(listing.Favorites);
        context.Listings.Remove(listing);

        await context.SaveChangesAsync();
        return true;
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (listing is null)
        {
            return null;
        }

        var imageUrls = listing.Images.Select(i => i.ImageUrl).ToList();

        var relatedOrders = await context.Orders
            .Where(o => o.ListingId == id)
            .ToListAsync(cancellationToken);
        if (relatedOrders.Count > 0)
        {
            context.Orders.RemoveRange(relatedOrders);
        }

        var relatedConversations = await context.Conversations
            .Where(c => c.ListingId == id)
            .ToListAsync(cancellationToken);
        if (relatedConversations.Count > 0)
        {
            context.Conversations.RemoveRange(relatedConversations);
        }

        if (listing.Bids.Count > 0)
        {
            context.Bids.RemoveRange(listing.Bids);
        }

        context.Listings.Remove(listing);
        await context.SaveChangesAsync(cancellationToken);

        return imageUrls;
    }

    public async Task<Bid?> AddBidAsync(
        int listingId,
        int bidderId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var listingExists = await context.Listings
            .AsNoTracking()
            .AnyAsync(l => l.Id == listingId && l.Status != "archived", cancellationToken);

        if (!listingExists)
        {
            return null;
        }

        var bid = new Bid
        {
            ListingId = listingId,
            BidderId = bidderId,
            Amount = amount,
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        context.Bids.Add(bid);
        await context.SaveChangesAsync(cancellationToken);

        return await context.Bids
            .AsNoTracking()
            .Include(b => b.Bidder)
            .FirstOrDefaultAsync(b => b.Id == bid.Id, cancellationToken);
    }
}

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
                    DisplayOrder = i
                });
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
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
    }
}

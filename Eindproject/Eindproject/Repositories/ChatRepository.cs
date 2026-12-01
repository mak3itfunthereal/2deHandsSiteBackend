using Eindproject.Data;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Repositories;

public class ChatRepository(ApplicationDbContext context) : IChatRepository
{
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    public async Task EnsureSeedConversationsAsync(CancellationToken cancellationToken = default)
    {
        if (await context.Conversations.AnyAsync(cancellationToken))
        {
            return;
        }

        await SeedLock.WaitAsync(cancellationToken);
        try
        {
            if (await context.Conversations.AnyAsync(cancellationToken))
            {
                return;
            }

            var listings = await context.Listings
                .AsNoTracking()
                .Where(l => l.Status != "archived")
                .OrderBy(l => l.Id)
                .Take(2)
                .ToListAsync(cancellationToken);

            var users = await context.Users
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .Take(2)
                .ToListAsync(cancellationToken);

            if (listings.Count == 0 || users.Count == 0)
            {
                return;
            }

            var buyerId = users.Count > 1 ? users[1].Id : users[0].Id;
            var now = DateTime.UtcNow;

            foreach (var listing in listings)
            {
                var conv = new Conversation
                {
                    ListingId = listing.Id,
                    BuyerId = buyerId,
                    CreatedAt = now.AddHours(-2),
                    Messages =
                    [
                        new Message
                        {
                            SenderId = buyerId,
                            Body = $"Hello, is {listing.Title} still available?",
                            IsRead = true,
                            SentAt = now.AddHours(-2)
                        },
                        new Message
                        {
                            SenderId = listing.SellerId,
                            Body = $"Hello! Yes, {listing.Title} is still available.",
                            IsRead = false,
                            SentAt = now.AddHours(-1)
                        }
                    ]
                };

                context.Conversations.Add(conv);
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            SeedLock.Release();
        }
    }

    public async Task<IReadOnlyList<Conversation>> GetAllAsync(
        int? participantUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.Conversations
            .AsNoTracking()
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Images)
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Seller)
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Bids)
                    .ThenInclude(b => b.Bidder)
            .Include(c => c.Buyer)
            .Include(c => c.Messages)
                .ThenInclude(m => m.Sender)
            .Where(c => c.Listing != null && c.Listing.Status != "archived")
            .AsQueryable();

        if (participantUserId.HasValue)
        {
            var userId = participantUserId.Value;
            query = query.Where(c => c.BuyerId == userId || c.Listing!.SellerId == userId);
        }

        var items = await query.ToListAsync(cancellationToken);

        return items
            .OrderByDescending(c => c.Messages.Count > 0 ? c.Messages.Max(m => m.SentAt) : c.CreatedAt)
            .ToList();
    }

    public async Task<Conversation?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await context.Conversations
            .AsNoTracking()
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Images)
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Seller)
            .Include(c => c.Listing!)
                .ThenInclude(l => l.Bids)
                    .ThenInclude(b => b.Bidder)
            .Include(c => c.Buyer)
            .Include(c => c.Messages)
                .ThenInclude(m => m.Sender)
            .Where(c => c.Listing != null && c.Listing.Status != "archived")
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Conversation?> GetOrCreateForListingAsync(
        int listingId,
        int buyerId,
        CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == listingId && l.Status != "archived", cancellationToken);

        if (listing is null)
        {
            return null;
        }

        var existing = await context.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ListingId == listingId && c.BuyerId == buyerId, cancellationToken);

        if (existing is not null)
        {
            return await GetByIdAsync(existing.Id, cancellationToken);
        }

        var conversation = new Conversation
        {
            ListingId = listingId,
            BuyerId = buyerId,
            CreatedAt = DateTime.UtcNow,
            Messages =
            [
                new Message
                {
                    SenderId = listing.SellerId,
                    Body = $"Hello! You're viewing my listing for \"{listing.Title}\". Do you have any questions?",
                    IsRead = true,
                    SentAt = DateTime.UtcNow
                }
            ]
        };

        context.Conversations.Add(conversation);
        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(conversation.Id, cancellationToken);
    }

    public async Task<Conversation?> AddMessageAsync(
        int conversationId,
        int senderId,
        string body,
        decimal? offerAmount,
        CancellationToken cancellationToken = default)
    {
        var exists = await context.Conversations
            .AsNoTracking()
            .AnyAsync(c => c.Id == conversationId, cancellationToken);

        if (!exists)
        {
            return null;
        }

        var message = new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Body = body,
            OfferAmount = offerAmount,
            IsRead = false,
            SentAt = DateTime.UtcNow
        };

        context.Messages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(conversationId, cancellationToken);
    }

    public async Task<Dictionary<int, Order>> GetActiveOrdersByListingAsync(
        IEnumerable<int> listingIds,
        CancellationToken cancellationToken = default)
    {
        var ids = listingIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<int, Order>();
        }

        var orders = await context.Orders
            .AsNoTracking()
            .Where(o => ids.Contains(o.ListingId) && o.Status != "cancelled")
            .OrderByDescending(o => o.UpdatedAt)
            .ToListAsync(cancellationToken);

        var result = new Dictionary<int, Order>();
        foreach (var order in orders)
        {
            result.TryAdd(order.ListingId, order);
        }

        return result;
    }

    public async Task<Order?> LockAcceptedOfferAsync(
        int listingId,
        int buyerId,
        decimal agreedPrice,
        CancellationToken cancellationToken = default)
    {
        var listing = await context.Listings
            .Include(l => l.Bids)
            .FirstOrDefaultAsync(l => l.Id == listingId && l.Status != "archived", cancellationToken);

        if (listing is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        // Lock agreed_price in dbo.orders
        var order = await context.Orders
            .FirstOrDefaultAsync(
                o => o.ListingId == listingId && o.BuyerId == buyerId && o.Status == "pending_payment",
                cancellationToken);

        if (order is null)
        {
            order = new Order
            {
                ListingId = listingId,
                BuyerId = buyerId,
                AgreedPrice = agreedPrice,
                BuyerProtectionFee = 0.99m,
                ShippingCost = 0m,
                DeliveryMethod = "pickup",
                Status = "pending_payment",
                CreatedAt = now,
                UpdatedAt = now
            };
            context.Orders.Add(order);
        }
        else
        {
            order.AgreedPrice = agreedPrice;
            order.UpdatedAt = now;
        }

        // Update matching bid to accepted and decline competing active bids
        var matchingBid = listing.Bids
            .Where(b => b.BidderId == buyerId && b.Status != "retracted")
            .OrderByDescending(b => b.Amount == agreedPrice)
            .ThenByDescending(b => b.CreatedAt)
            .FirstOrDefault();

        foreach (var bid in listing.Bids.Where(b => b.Status == "active"))
        {
            bid.Status = matchingBid != null && bid.Id == matchingBid.Id ? "accepted" : "rejected";
        }

        if (matchingBid is null)
        {
            context.Bids.Add(new Bid
            {
                ListingId = listingId,
                BidderId = buyerId,
                Amount = agreedPrice,
                Status = "accepted",
                CreatedAt = now
            });
        }
        else
        {
            matchingBid.Amount = agreedPrice;
            matchingBid.Status = "accepted";
        }

        if (listing.Status == "active")
        {
            listing.Status = "reserved";
            listing.UpdatedAt = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<bool> RejectOfferAsync(
        int listingId,
        int buyerId,
        decimal? amount,
        CancellationToken cancellationToken = default)
    {
        var bids = await context.Bids
            .Where(b => b.ListingId == listingId && b.BidderId == buyerId && b.Status == "active")
            .ToListAsync(cancellationToken);

        if (bids.Count == 0)
        {
            return false;
        }

        foreach (var bid in bids)
        {
            if (!amount.HasValue || bid.Amount == amount.Value)
            {
                bid.Status = "rejected";
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> ResolveUserIdAsync(int? preferredUserId, CancellationToken cancellationToken = default)
    {
        if (preferredUserId.HasValue && preferredUserId.Value > 0)
        {
            var exists = await context.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == preferredUserId.Value, cancellationToken);
            if (exists)
            {
                return preferredUserId.Value;
            }
        }

        var fallbackId = await context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (fallbackId <= 0)
        {
            throw new InvalidOperationException("No users exist in the database.");
        }

        return fallbackId;
    }
}

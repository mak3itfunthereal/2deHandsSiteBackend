using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Services;

public class OrderService(ApplicationDbContext context) : IOrderService
{
    public async Task<OrderCreateResult> CreateAsync(int buyerId, int listingId)
    {
        var listing = await context.Set<Listing>()
            .AsNoTracking()
            .Where(item => item.Id == listingId)
            .Select(item => new { item.SellerId })
            .SingleOrDefaultAsync();

        if (listing is null)
        {
            return new OrderCreateResult(OrderCreateStatus.ListingNotFound);
        }

        if (listing.SellerId == buyerId)
        {
            return new OrderCreateResult(OrderCreateStatus.CannotBuyOwnListing);
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        var updatedListings = await context.Set<Listing>()
            .Where(item => item.Id == listingId && item.Status == "active")
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, "sold"));

        if (updatedListings == 0)
        {
            await transaction.RollbackAsync();
            return new OrderCreateResult(OrderCreateStatus.ListingUnavailable);
        }

        var order = new Order
        {
            ListingId = listingId,
            BuyerId = buyerId,
            Status = "pending"
        };
        context.Set<Order>().Add(order);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new OrderCreateResult(OrderCreateStatus.Created, new OrderDto
        {
            Id = order.Id,
            ListingId = order.ListingId,
            Status = order.Status
        });
    }
}

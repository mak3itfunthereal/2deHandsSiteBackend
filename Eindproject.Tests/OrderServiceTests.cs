using Eindproject.Data;
using Eindproject.Models;
using Eindproject.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateOrderMarksListingSoldAndRejectsAnotherBuyer()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Listings.Add(new Listing { Id = 12, SellerId = 9, Status = "active" });
        await database.Context.SaveChangesAsync();
        var service = new OrderService(database.Context);

        var created = await service.CreateAsync(buyerId: 3, listingId: 12);
        var secondPurchase = await service.CreateAsync(buyerId: 4, listingId: 12);

        Assert.Equal(OrderCreateStatus.Created, created.Status);
        Assert.NotNull(created.Order);
        Assert.Equal(12, created.Order.ListingId);
        Assert.Equal("pending", created.Order.Status);
        Assert.Equal(OrderCreateStatus.ListingUnavailable, secondPurchase.Status);
        Assert.Equal(
            "sold",
            (await database.Context.Listings.AsNoTracking().SingleAsync()).Status);
        Assert.Single(await database.Context.Orders.ToListAsync());
    }

    [Fact]
    public async Task CreateOrderRejectsUnknownAndOwnListings()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Listings.Add(new Listing { Id = 12, SellerId = 3, Status = "active" });
        await database.Context.SaveChangesAsync();
        var service = new OrderService(database.Context);

        var missing = await service.CreateAsync(buyerId: 4, listingId: 99);
        var ownListing = await service.CreateAsync(buyerId: 3, listingId: 12);

        Assert.Equal(OrderCreateStatus.ListingNotFound, missing.Status);
        Assert.Equal(OrderCreateStatus.CannotBuyOwnListing, ownListing.Status);
        Assert.Equal("active", (await database.Context.Listings.SingleAsync()).Status);
        Assert.Empty(await database.Context.Orders.ToListAsync());
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection connection;

        private TestDatabase(SqliteConnection connection, ApplicationDbContext context)
        {
            this.connection = connection;
            Context = context;
        }

        public ApplicationDbContext Context { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new ApplicationDbContext(options);
            await context.Database.EnsureCreatedAsync();
            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}

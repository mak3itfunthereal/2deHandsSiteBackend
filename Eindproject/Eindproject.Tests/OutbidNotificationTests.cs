using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eindproject.Tests;

public class OutbidNotificationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ApplicationDbContext _dbContext;
    private readonly FakeEmailSender _emailSender;
    private readonly ProductService _productService;

    public OutbidNotificationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-outbid-test-{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"OutbidDb_{Guid.NewGuid():N}")
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _dbContext.Users.AddRange(
            new User { Id = 1, Username = "Seller", Email = "seller@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 2, Username = "Alice", Email = "alice@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 3, Username = "Bob", Email = "bob@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" }
        );
        _dbContext.SaveChanges();

        _emailSender = new FakeEmailSender();
        var outbidService = new OutbidNotificationService(
            _emailSender,
            FakeEmailSender.CreateTestConfiguration("https://eindproject-meld.vercel.app"),
            NullLogger<OutbidNotificationService>.Instance);

        var storage = new ImageStorageService(_tempDir);
        var boostStore = new ListingBoostStore(Path.Combine(_tempDir, "boosts.json"), []);
        var repo = new ProductRepository(_dbContext);
        _productService = new ProductService(repo, storage, boostStore, outbidService);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task AddBidAsync_SendsOutbidEmailWithAdLinkWhenTopBidIsSurpassedByAnotherUser()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Batavus Oldtimer Bike",
            PriceAmount = 200m,
            Category = "Category 1",
            State = "Good"
        }, sellerId: 1);

        // Alice places initial top bid of €120 (no one outbid yet)
        var firstBid = await _productService.AddBidAsync(listing.Id, 120m, bidderId: 2);
        Assert.NotNull(firstBid);
        Assert.False(firstBid.OutbidNotificationSent);
        Assert.Empty(_emailSender.SentOutbidEmails);

        // Alice raises her own bid to €130 -> should NOT notify herself
        var selfRaise = await _productService.AddBidAsync(listing.Id, 130m, bidderId: 2);
        Assert.NotNull(selfRaise);
        Assert.False(selfRaise.OutbidNotificationSent);
        Assert.Empty(_emailSender.SentOutbidEmails);

        // Bob places lower bid €110 -> Alice keeps top bid, NO outbid email
        var lowerBid = await _productService.AddBidAsync(listing.Id, 110m, bidderId: 3);
        Assert.NotNull(lowerBid);
        Assert.False(lowerBid.OutbidNotificationSent);
        Assert.Empty(_emailSender.SentOutbidEmails);

        // Bob outbids Alice with €155 -> MUST detect and email Alice with direct ad link!
        var winningBid = await _productService.AddBidAsync(listing.Id, 155m, bidderId: 3);
        Assert.NotNull(winningBid);
        Assert.True(winningBid.OutbidNotificationSent);

        var email = Assert.Single(_emailSender.SentOutbidEmails);
        Assert.Equal("alice@example.com", email.Email);
        Assert.Equal("Alice", email.BidderName);
        Assert.Equal("Batavus Oldtimer Bike", email.ListingTitle);
        Assert.Equal(130m, email.PreviousAmount);
        Assert.Equal(155m, email.NewAmount);
        Assert.Equal($"https://eindproject-meld.vercel.app/#/product/{listing.Id}", email.AdLink);
    }

    [Fact]
    public async Task AddBidAsync_DoesNotFailBidCreationWhenSmtpThrows()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Vintage Watch",
            PriceAmount = 150m,
            Category = "Category 4"
        }, sellerId: 1);

        await _productService.AddBidAsync(listing.Id, 100m, bidderId: 2);

        _emailSender.ThrowOnOutbidEmail = true;
        var secondBid = await _productService.AddBidAsync(listing.Id, 120m, bidderId: 3);

        Assert.NotNull(secondBid);
        Assert.Equal(120m, secondBid.Amount);
        Assert.False(secondBid.OutbidNotificationSent);
    }
}

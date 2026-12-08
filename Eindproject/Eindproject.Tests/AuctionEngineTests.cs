using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eindproject.Tests;

public class AuctionEngineTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ApplicationDbContext _dbContext;
    private readonly FakeEmailSender _emailSender;
    private readonly AuctionStore _auctionStore;
    private readonly ProductService _productService;
    private readonly AuctionClosingService _closingService;

    public AuctionEngineTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-auction-test-{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"AuctionDb_{Guid.NewGuid():N}")
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _dbContext.Users.AddRange(
            new User { Id = 1, Username = "Seller", Email = "seller@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 2, Username = "Alice", Email = "alice@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 3, Username = "Bob", Email = "bob@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" }
        );
        _dbContext.SaveChanges();

        _emailSender = new FakeEmailSender();
        var config = FakeEmailSender.CreateTestConfiguration("https://eindproject-meld.vercel.app");
        var outbidService = new OutbidNotificationService(
            _emailSender, config, NullLogger<OutbidNotificationService>.Instance);

        var storage = new ImageStorageService(_tempDir);
        var boostStore = new ListingBoostStore(Path.Combine(_tempDir, "boosts.json"), []);
        _auctionStore = new AuctionStore(Path.Combine(_tempDir, "auction-state.json"));
        var productRepo = new ProductRepository(_dbContext);
        var chatRepo = new ChatRepository(_dbContext);

        _productService = new ProductService(productRepo, storage, boostStore, outbidService, _auctionStore);
        _closingService = new AuctionClosingService(
            _auctionStore, productRepo, chatRepo, _emailSender, config, NullLogger<AuctionClosingService>.Instance);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void AutoBidCalculator_RaisesByMinimumStepUpToMaxCeiling()
    {
        Assert.Equal(151m, AutoBidCalculator.CalculateAutoRaiseAmount(150m, 200m));
        Assert.Equal(150.50m, AutoBidCalculator.CalculateAutoRaiseAmount(150m, 150.50m));
        Assert.Null(AutoBidCalculator.CalculateAutoRaiseAmount(200m, 200m));
        Assert.Null(AutoBidCalculator.CalculateAutoRaiseAmount(210m, 200m));
    }

    [Fact]
    public async Task AddBidAsync_ProxyAutoRaisesByMinimumStepToKeepLeadUpToUserMax()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Vintage Espresso Machine",
            PriceAmount = 250m,
            Category = "Category 3"
        }, sellerId: 1);

        // Alice places €120 with auto-bid max €200
        var aliceBid = await _productService.AddBidAsync(listing.Id, 120m, bidderId: 2, maxAmount: 200m);
        Assert.NotNull(aliceBid);
        Assert.False(aliceBid.AutoBidTriggered);

        // Bob manually bids €150 -> Alice auto-raises to €151 and keeps the lead; Bob gets outbid alert
        var bobBid = await _productService.AddBidAsync(listing.Id, 150m, bidderId: 3);
        Assert.NotNull(bobBid);
        Assert.True(bobBid.AutoBidTriggered);
        Assert.Equal(151m, bobBid.LeadingBidAmount);
        var outbidEmail = Assert.Single(_emailSender.SentOutbidEmails);
        Assert.Equal("bob@example.com", outbidEmail.Email);
        Assert.Equal(151m, outbidEmail.NewAmount);

        // Bob comes back with €180 max €250 -> beats Alice's €200 ceiling at €201
        var bobWinsLead = await _productService.AddBidAsync(listing.Id, 180m, bidderId: 3, maxAmount: 250m);
        Assert.NotNull(bobWinsLead);
        Assert.True(bobWinsLead.AutoBidTriggered);
        Assert.Equal(201m, bobWinsLead.Amount);
        Assert.Equal(201m, bobWinsLead.LeadingBidAmount);
    }

    [Fact]
    public async Task CloseExpiredAuctionsAsync_ClosesAuctionLocksOrderAndEmailsWinnerAndSeller()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Nikon FM2 Camera",
            PriceAmount = 300m,
            Category = "Category 2",
            AuctionEndAt = DateTime.UtcNow.AddHours(2)
        }, sellerId: 1);

        await _productService.AddBidAsync(listing.Id, 240m, bidderId: 2);
        await _productService.AddBidAsync(listing.Id, 275m, bidderId: 3);

        // Fast-forward deadline to expired
        _auctionStore.SetAuctionEndAt(listing.Id, DateTime.UtcNow.AddMinutes(-1));

        var closed = await _closingService.CloseExpiredAuctionsAsync();
        Assert.Equal(1, closed);

        var dbListing = await _dbContext.Listings.FindAsync(listing.Id);
        Assert.Equal("sold", dbListing!.Status);

        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.ListingId == listing.Id && o.BuyerId == 3);
        Assert.NotNull(order);
        Assert.Equal(275m, order.AgreedPrice);

        var wonEmail = Assert.Single(_emailSender.SentAuctionWonEmails);
        Assert.Equal("bob@example.com", wonEmail.Email);
        Assert.Equal(275m, wonEmail.WinningAmount);

        var sellerEmail = Assert.Single(_emailSender.SentAuctionEndedSellerEmails);
        Assert.Equal("seller@example.com", sellerEmail.Email);
        Assert.Equal("Bob", sellerEmail.WinnerName);
        Assert.Equal(275m, sellerEmail.WinningAmount);
    }

    [Fact]
    public async Task CloseExpiredAuctionsAsync_ArchivesExpiredAuctionWithNoBidsAndEmailsSeller()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Unsold Poster",
            PriceAmount = 40m,
            Category = "Category 3",
            AuctionEndAt = DateTime.UtcNow.AddMinutes(-5)
        }, sellerId: 1);

        var closed = await _closingService.CloseExpiredAuctionsAsync();
        Assert.Equal(1, closed);

        var dbListing = await _dbContext.Listings.FindAsync(listing.Id);
        Assert.Equal("archived", dbListing!.Status);
        Assert.Empty(_emailSender.SentAuctionWonEmails);

        var sellerEmail = Assert.Single(_emailSender.SentAuctionEndedSellerEmails);
        Assert.Equal("seller@example.com", sellerEmail.Email);
        Assert.Null(sellerEmail.WinnerName);
        Assert.Null(sellerEmail.WinningAmount);
    }
}

using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eindproject.Tests;

public class ChatServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ApplicationDbContext _dbContext;
    private readonly ProductService _productService;
    private readonly ChatService _chatService;
    private readonly FakeEmailSender _emailSender;

    public ChatServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-chat-test-{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ChatDb_{Guid.NewGuid():N}")
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _dbContext.Users.AddRange(
            new User { Id = 1, Username = "LucasSeller", Email = "seller@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 2, Username = "EmmaBuyer", Email = "emma@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" },
            new User { Id = 3, Username = "LarsBuyer", Email = "lars@example.com", PasswordHash = "h", IsVerified = true, CreatedAt = DateTime.UtcNow, Role = "user" }
        );
        _dbContext.SaveChanges();

        _emailSender = new FakeEmailSender();
        var outbidService = new OutbidNotificationService(
            _emailSender,
            FakeEmailSender.CreateTestConfiguration(),
            NullLogger<OutbidNotificationService>.Instance);

        var storage = new ImageStorageService(_tempDir);
        var boostStore = new ListingBoostStore(Path.Combine(_tempDir, "boosts.json"), []);
        var productRepo = new ProductRepository(_dbContext);
        var chatRepo = new ChatRepository(_dbContext);

        _productService = new ProductService(productRepo, storage, boostStore, outbidService);
        _chatService = new ChatService(chatRepo, productRepo, storage, outbidService);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task ChatMessagesAndAcceptOffer_PersistsThreadAndLocksAgreedPriceInOrders()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Canon AE-1 Camera",
            PriceAmount = 160m,
            Category = "Category 2",
            State = "Like new"
        }, sellerId: 1);

        // Emma starts chat thread and sends a formal offer message
        var conv = await _chatService.StartOrGetConversationAsync(
            new CreateConversationRequestDto
            {
                ListingId = listing.Id,
                InitialMessage = "I offer €135. Can I pick it up tomorrow?"
            },
            currentUserId: 2);

        Assert.NotNull(conv);
        Assert.Equal("pending", conv.OfferStatus);
        Assert.Null(conv.AcceptedPrice);
        Assert.Contains(conv.Messages, m => m.Text.Contains("I offer €135") && m.OfferAmount == 135m && m.Sender == "me");

        // Reload from DB to verify persistence
        var reloaded = await _chatService.GetConversationByIdAsync(int.Parse(conv.Id), currentUserId: 2);
        Assert.NotNull(reloaded);
        Assert.Contains(reloaded.Messages, m => m.OfferAmount == 135m);

        // Seller clicks Accept -> locks agreed_price = 135 in dbo.orders and accepts bid
        var accepted = await _chatService.UpdateOfferStatusAsync(
            int.Parse(conv.Id),
            new UpdateOfferStatusRequestDto { Status = "accepted" },
            actorUserId: 1);

        Assert.NotNull(accepted);
        Assert.Equal("accepted", accepted.OfferStatus);
        Assert.Equal(135m, accepted.AcceptedPrice);
        Assert.Contains(accepted.Messages, m => m.Text.Contains("Agreed! I accept your offer of €135"));

        // Verify locked agreed_price inside dbo.orders and bid status inside dbo.bids
        var dbOrder = await _dbContext.Orders.FirstOrDefaultAsync(o => o.ListingId == listing.Id && o.BuyerId == 2);
        Assert.NotNull(dbOrder);
        Assert.Equal(135m, dbOrder.AgreedPrice);
        Assert.Equal("pending_payment", dbOrder.Status);

        var dbBid = await _dbContext.Bids.FirstOrDefaultAsync(b => b.ListingId == listing.Id && b.BidderId == 2);
        Assert.NotNull(dbBid);
        Assert.Equal("accepted", dbBid.Status);
        Assert.Equal(135m, dbBid.Amount);

        var dbListing = await _dbContext.Listings.FindAsync(listing.Id);
        Assert.Equal("reserved", dbListing!.Status);
    }

    [Fact]
    public async Task RejectOffer_MarksBidRejectedWithoutCreatingOrder()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Desk Chair",
            PriceAmount = 100m,
            Category = "Category 3"
        }, sellerId: 1);

        var conv = await _chatService.StartOrGetConversationAsync(
            new CreateConversationRequestDto
            {
                ListingId = listing.Id,
                InitialMessage = "I offer €60.",
                OfferAmount = 60m
            },
            currentUserId: 2);

        var rejected = await _chatService.UpdateOfferStatusAsync(
            int.Parse(conv!.Id),
            new UpdateOfferStatusRequestDto { Status = "rejected", Amount = 60m },
            actorUserId: 1);

        Assert.NotNull(rejected);
        Assert.Equal("rejected", rejected.OfferStatus);
        Assert.Null(rejected.AcceptedPrice);
        Assert.Empty(_dbContext.Orders.Where(o => o.ListingId == listing.Id));
    }

    [Fact]
    public async Task SendMessageAsync_RejectsEmptyMessages()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Coffee Table",
            PriceAmount = 75m,
            Category = "Category 3"
        }, sellerId: 1);

        var conv = await _chatService.StartOrGetConversationAsync(
            new CreateConversationRequestDto { ListingId = listing.Id },
            currentUserId: 2);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _chatService.SendMessageAsync(
                int.Parse(conv!.Id),
                new SendMessageRequestDto { Text = "   " },
                currentUserId: 2));
    }

    [Fact]
    public async Task UpdateOfferStatus_RejectsBuyerAcceptingOwnOfferAndFlagsIsSeller()
    {
        var listing = await _productService.CreateProductAsync(new ProductDto
        {
            Title = "Record Player",
            PriceAmount = 120m,
            Category = "Category 2"
        }, sellerId: 1);

        var buyerConv = await _chatService.StartOrGetConversationAsync(
            new CreateConversationRequestDto
            {
                ListingId = listing.Id,
                InitialMessage = "I offer €90.",
                OfferAmount = 90m
            },
            currentUserId: 2);

        Assert.NotNull(buyerConv);
        Assert.False(buyerConv.IsSeller);

        var sellerConv = await _chatService.GetConversationByIdAsync(int.Parse(buyerConv.Id), currentUserId: 1);
        Assert.NotNull(sellerConv);
        Assert.True(sellerConv.IsSeller);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _chatService.UpdateOfferStatusAsync(
                int.Parse(buyerConv.Id),
                new UpdateOfferStatusRequestDto { Status = "accepted", Amount = 90m },
                actorUserId: 2));
    }
}

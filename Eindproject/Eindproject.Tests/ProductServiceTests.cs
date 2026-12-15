using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Eindproject.Tests;

public class ProductServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ApplicationDbContext _dbContext;
    private readonly ImageStorageService _imageStorage;
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-prod-test-{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"TestDb_{Guid.NewGuid():N}")
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _dbContext.Users.Add(new User
        {
            Id = 1,
            Username = "Lucas",
            Email = "lucas@example.com",
            PasswordHash = "hash",
            IsVerified = true,
            CreatedAt = DateTime.UtcNow,
            Role = "user"
        });
        _dbContext.SaveChanges();

        _imageStorage = new ImageStorageService(_tempDir);
        var boostStore = new ListingBoostStore(Path.Combine(_tempDir, "boosts.json"), []);
        var outbidService = new OutbidNotificationService(
            new FakeEmailSender(),
            FakeEmailSender.CreateTestConfiguration(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OutbidNotificationService>.Instance);
        var repository = new ProductRepository(_dbContext);
        _service = new ProductService(repository, _imageStorage, boostStore, outbidService);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    private static string CreateSampleDataUrl()
    {
        using var surface = SKSurface.Create(new SKImageInfo(600, 450, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.SteelBlue);
        using var img = surface.Snapshot();
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return $"data:image/png;base64,{Convert.ToBase64String(data.ToArray())}";
    }

    [Fact]
    public async Task CreateProductAsync_PersistsListingAndCompressesDataUrlIntoThumbnail()
    {
        var input = new ProductDto
        {
            Title = "Vintage Gazelle Bike",
            PriceAmount = 195m,
            Category = "Category 1",
            State = "Like new",
            Description = "Stored safely in DB with compressed thumbnail.",
            Image = CreateSampleDataUrl()
        };

        var created = await _service.CreateProductAsync(input);

        Assert.True(created.Id > 0);
        Assert.Equal("Vintage Gazelle Bike", created.Title);
        Assert.Equal("€ 195", created.Price);
        Assert.Equal("Like new", created.State);
        Assert.StartsWith("/api/images/uploads/", created.Image);
        Assert.EndsWith(".webp", created.Image);
        Assert.EndsWith("_thumb.webp", created.Thumbnail);

        var dbImage = await _dbContext.ListingImages.FirstOrDefaultAsync(i => i.ListingId == created.Id);
        Assert.NotNull(dbImage);
        Assert.Equal(created.Image, dbImage.ImageUrl);
    }

    [Fact]
    public async Task GetProductsAsync_FiltersByQueryCategoryAndPrice()
    {
        await _service.CreateProductAsync(new ProductDto
        {
            Title = "Retro Desk Lamp",
            PriceAmount = 35m,
            Category = "Category 3",
            State = "Good",
            Image = "https://images.unsplash.com/photo-1?w=800&h=600"
        });
        await _service.CreateProductAsync(new ProductDto
        {
            Title = "Carbon Road Bike",
            PriceAmount = 650m,
            Category = "Category 1",
            State = "New",
            Image = "https://images.unsplash.com/photo-2?w=800&h=600"
        });

        var bikeResults = await _service.GetProductsAsync(query: "Carbon", category: "Category 1", minPrice: 500m);
        Assert.Single(bikeResults);
        Assert.Equal("Carbon Road Bike", bikeResults[0].Title);
    }

    [Fact]
    public async Task MarkAsSoldAndSoftDelete_UpdatesStatusToSoldAndArchivesInDatabase()
    {
        var created = await _service.CreateProductAsync(new ProductDto
        {
            Title = "Camera Tripod",
            PriceAmount = 50m,
            Category = "Category 2",
            State = "Used",
            Image = CreateSampleDataUrl()
        });

        var mainFileName = Path.GetFileName(created.Image);
        Assert.NotNull(_imageStorage.GetImageFilePath(mainFileName));

        var bid = await _service.AddBidAsync(created.Id, 42m);
        Assert.NotNull(bid);
        Assert.Equal(42m, bid.Amount);

        var sold = await _service.MarkAsSoldAsync(created.Id);
        Assert.NotNull(sold);
        Assert.Equal("sold", sold.AdStatus);

        // Soft delete sets status to archived in DB and hides from queries while preserving row
        var softDeleted = await _service.DeleteProductAsync(created.Id, permanent: false);
        Assert.True(softDeleted);
        Assert.Null(await _service.GetProductByIdAsync(created.Id));

        var dbRecord = await _dbContext.Listings.FindAsync(created.Id);
        Assert.NotNull(dbRecord);
        Assert.Equal("archived", dbRecord.Status);

        // Permanent delete removes DB record and uploaded image files
        var hardDeleted = await _service.DeleteProductAsync(created.Id, permanent: true);
        Assert.True(hardDeleted);
        Assert.Null(await _dbContext.Listings.FindAsync(created.Id));
        Assert.Null(_imageStorage.GetImageFilePath(mainFileName));
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidatesAndUpdatesStatus()
    {
        var created = await _service.CreateProductAsync(new ProductDto
        {
            Title = "Wooden Table",
            PriceAmount = 120m,
            Category = "Category 3",
            State = "Good"
        });

        var reserved = await _service.UpdateStatusAsync(created.Id, "reserved");
        Assert.NotNull(reserved);
        Assert.Equal("reserved", reserved.AdStatus);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateStatusAsync(created.Id, "invalid_status"));
    }

    [Fact]
    public async Task GetProductsAsync_RanksBoostedAdsFirstAtTopOfQueryResults()
    {
        var normalOld = await _service.CreateProductAsync(new ProductDto
        {
            Title = "Standard Desk",
            PriceAmount = 80m,
            Category = "Category 3",
            State = "Good"
        });
        var boostedItem = await _service.CreateProductAsync(new ProductDto
        {
            Title = "Boosted Vintage Desk",
            PriceAmount = 200m,
            Category = "Category 3",
            State = "Like new",
            Top = true
        });
        var normalNewest = await _service.CreateProductAsync(new ProductDto
        {
            Title = "Newest Unboosted Desk",
            PriceAmount = 40m,
            Category = "Category 3",
            State = "Used"
        });

        // Default relevance sort ranks boosted item first, ahead of newer unboosted items
        var results = await _service.GetProductsAsync(query: "Desk");
        Assert.Equal(3, results.Count);
        Assert.Equal(boostedItem.Id, results[0].Id);
        Assert.True(results[0].Top);
        Assert.True(results[0].IsBoosted);
        Assert.Equal(normalNewest.Id, results[1].Id);
        Assert.Equal(normalOld.Id, results[2].Id);

        // Even with price_asc sort, boosted ads stay at the top of results
        var sortedByPrice = await _service.GetProductsAsync(query: "Desk", sort: "price_asc");
        Assert.Equal(boostedItem.Id, sortedByPrice[0].Id);
        Assert.Equal(normalNewest.Id, sortedByPrice[1].Id);
        Assert.Equal(normalOld.Id, sortedByPrice[2].Id);
    }
}

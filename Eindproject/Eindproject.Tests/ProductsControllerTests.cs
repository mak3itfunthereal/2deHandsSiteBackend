using Eindproject.Controllers;
using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Tests;

public class ProductsControllerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ApplicationDbContext _dbContext;
    private readonly ProductsController _controller;

    public ProductsControllerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-ctrl-test-{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"CtrlDb_{Guid.NewGuid():N}")
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _dbContext.Users.Add(new User
        {
            Id = 1,
            Username = "Seller",
            Email = "seller@example.com",
            PasswordHash = "hash",
            IsVerified = true,
            CreatedAt = DateTime.UtcNow,
            Role = "user"
        });
        _dbContext.SaveChanges();

        var storage = new ImageStorageService(_tempDir);
        var repository = new ProductRepository(_dbContext);
        var service = new ProductService(repository, storage);
        _controller = new ProductsController(service);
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

    [Fact]
    public async Task CreateAndUpdate_CreatesAdWithPriceAndCategoryAndUpdatesDetails()
    {
        var createResult = await _controller.Create(new ProductDto
        {
            Title = "Batavus Oldtimer",
            PriceAmount = 210m,
            Category = "Category 1",
            State = "Good",
            Description = "Rijdt soepel."
        }, CancellationToken.None);

        var createdAt = Assert.IsType<CreatedAtActionResult>(createResult.Result);
        var created = Assert.IsType<ProductDto>(createdAt.Value);
        Assert.Equal("Batavus Oldtimer", created.Title);
        Assert.Equal(210m, created.PriceAmount);
        Assert.Equal("Category 1", created.Category);

        var updateResult = await _controller.Update(created.Id, new ProductDto
        {
            Title = "Batavus Oldtimer Luxe",
            PriceAmount = 240m,
            AdStatus = "reserved",
            Description = "Gereserveerd."
        }, CancellationToken.None);

        var okUpdate = Assert.IsType<OkObjectResult>(updateResult.Result);
        var updated = Assert.IsType<ProductDto>(okUpdate.Value);
        Assert.Equal("Batavus Oldtimer Luxe", updated.Title);
        Assert.Equal(240m, updated.PriceAmount);
        Assert.Equal("reserved", updated.AdStatus);
    }

    [Fact]
    public async Task Create_RejectsNegativePrice()
    {
        var result = await _controller.Create(new ProductDto
        {
            Title = "Invalid Item",
            PriceAmount = -5m,
            Category = "Category 1"
        }, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task MarkAsSoldAndSoftDeleteEndpoints_ReturnExpectedResponses()
    {
        var createResult = await _controller.Create(new ProductDto
        {
            Title = "Sony Headphones",
            PriceAmount = 95m,
            Category = "Category 2",
            State = "Like new"
        }, CancellationToken.None);
        var created = Assert.IsType<ProductDto>(Assert.IsType<CreatedAtActionResult>(createResult.Result).Value);

        var soldResult = await _controller.MarkAsSold(created.Id, CancellationToken.None);
        var soldDto = Assert.IsType<ProductDto>(Assert.IsType<OkObjectResult>(soldResult.Result).Value);
        Assert.Equal("sold", soldDto.AdStatus);

        var softDeleteResult = await _controller.SoftDelete(created.Id, CancellationToken.None);
        Assert.IsType<OkObjectResult>(softDeleteResult);

        // Once archived, GetById and MarkAsSold return NotFound
        var getAfterSoftDelete = await _controller.GetById(created.Id, CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(getAfterSoftDelete.Result);

        var soldMissing = await _controller.MarkAsSold(created.Id, CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(soldMissing.Result);
    }

    [Fact]
    public async Task UpdateStatus_RejectsInvalidStatusWithBadRequest()
    {
        var createResult = await _controller.Create(new ProductDto
        {
            Title = "Desk Monitor",
            PriceAmount = 140m,
            Category = "Category 2"
        }, CancellationToken.None);
        var created = Assert.IsType<ProductDto>(Assert.IsType<CreatedAtActionResult>(createResult.Result).Value);

        var badResult = await _controller.UpdateStatus(
            created.Id,
            new UpdateProductStatusRequestDto { Status = "bogus" },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(badResult.Result);
    }
}

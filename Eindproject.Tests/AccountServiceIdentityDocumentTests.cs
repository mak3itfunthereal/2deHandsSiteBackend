using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;
using Eindproject.Services;
using Microsoft.Extensions.Configuration;

namespace Eindproject.Tests;

public class AccountServiceIdentityDocumentTests
{
    [Fact]
    public async Task SubmitStoresPendingDocumentAndRejectsAnotherPendingUpload()
    {
        var repository = new InMemoryAccountRepository();
        repository.User = new User { Id = 7 };
        var service = CreateService(repository);

        var submitted = await service.SubmitIdentityDocumentAsync(
            7, "image/jpeg", [0xff, 0xd8, 0xff]);
        var duplicate = await service.SubmitIdentityDocumentAsync(
            7, "image/jpeg", [0xff, 0xd8, 0xff]);

        Assert.True(submitted);
        Assert.False(duplicate);
        Assert.Equal(IdentityDocumentStatus.Pending, repository.Document?.Status);
        Assert.Equal(new byte[] { 0xff, 0xd8, 0xff }, repository.Document?.DocumentData);
    }

    [Theory]
    [InlineData(IdentityDocumentStatus.Verified)]
    [InlineData(IdentityDocumentStatus.Rejected)]
    public async Task ReviewChangesStatusAndDeletesImageBytes(string decision)
    {
        var repository = new InMemoryAccountRepository
        {
            User = new User { Id = 7 },
            Document = new IdentityDocument
            {
                UserId = 7,
                ContentType = "image/png",
                DocumentData = [0x89, 0x50, 0x4e, 0x47],
                Status = IdentityDocumentStatus.Pending
            }
        };
        var service = CreateService(repository);

        var status = await service.ReviewIdentityDocumentAsync(7, decision);

        Assert.Equal(decision, status);
        Assert.Null(repository.Document?.DocumentData);
        Assert.NotNull(repository.Document?.ReviewedAt);
    }

    private static AccountService CreateService(IAccountRepository repository)
    {
        var configuration = new ConfigurationBuilder().Build();
        return new AccountService(repository, configuration, new NoOpEmailSender());
    }

    private sealed class NoOpEmailSender : IEmailSender
    {
        public Task SendPasswordResetAsync(string email, string resetLink) =>
            Task.CompletedTask;

        public Task<bool> SendListingReportReviewAsync(
            string email,
            int listingId,
            string reviewMessage) =>
            Task.FromResult(false);

        public Task SendOutbidNotificationAsync(
            string email,
            string bidderName,
            string listingTitle,
            decimal previousAmount,
            decimal newAmount,
            string adLink) =>
            Task.CompletedTask;

        public Task SendAuctionWonAsync(
            string email,
            string winnerName,
            string listingTitle,
            decimal winningAmount,
            string adLink) =>
            Task.CompletedTask;

        public Task SendAuctionEndedSellerAsync(
            string email,
            string sellerName,
            string listingTitle,
            string? winnerName,
            decimal? winningAmount,
            string adLink) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryAccountRepository : IAccountRepository
    {
        public User? User { get; set; }
        public IdentityDocument? Document { get; set; }

        public Task<User?> GetByEmailAsync(string email) => Task.FromResult<User?>(null);

        public Task<User?> GetByIdAsync(int id) =>
            Task.FromResult(User?.Id == id ? User : null);

        public Task<bool> EmailExistsAsync(string email) => Task.FromResult(false);

        public Task<User> CreateAsync(User user) => Task.FromResult(user);

        public Task UpdateAsync(User user)
        {
            User = user;
            return Task.CompletedTask;
        }

        public Task UpsertProfileAsync(int userId, string? city, string? bio) =>
            Task.CompletedTask;

        public Task<PasswordResetToken?> GetPasswordResetTokenAsync(string tokenHash) =>
            Task.FromResult<PasswordResetToken?>(null);

        public Task AddPasswordResetTokenAsync(PasswordResetToken token) =>
            Task.CompletedTask;

        public Task<IdentityDocument?> GetIdentityDocumentAsync(int userId) =>
            Task.FromResult(Document?.UserId == userId ? Document : null);

        public Task SaveIdentityDocumentAsync(IdentityDocument document)
        {
            Document = document;
            return Task.CompletedTask;
        }

        public Task<List<PendingIdentityDocumentDto>> GetPendingIdentityDocumentsAsync() =>
            Task.FromResult(Document?.Status == IdentityDocumentStatus.Pending && User is not null
                ? [new PendingIdentityDocumentDto
                {
                    UserId = User.Id,
                    Username = User.Username,
                    Email = User.Email,
                    UploadedAt = Document.UploadedAt
                }]
                : new List<PendingIdentityDocumentDto>());

        public Task CompletePasswordResetAsync(
            User user,
            PasswordResetToken token,
            string passwordHash) => Task.CompletedTask;
    }
}

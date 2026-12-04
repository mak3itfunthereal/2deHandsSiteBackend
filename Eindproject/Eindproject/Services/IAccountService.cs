using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Services;

public interface IAccountService
{
    Task<User?> ValidateLoginAsync(LoginRequestDto request);

    Task<User?> GetByIdAsync(int id);

    Task<string> GetIdentityVerificationStatusAsync(int userId);

    Task<bool> SubmitIdentityDocumentAsync(int userId, string contentType, byte[] documentData);

    Task<IdentityDocument?> GetIdentityDocumentForReviewAsync(int userId);

    Task<List<PendingIdentityDocumentDto>> GetPendingIdentityDocumentsAsync();

    Task<string?> ReviewIdentityDocumentAsync(int userId, string decision);

    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);

    Task<AccountDto?> RegisterAsync(RegisterRequestDto request);

    Task RequestPasswordResetAsync(string email);

    Task<bool> ResetPasswordAsync(ResetPasswordRequestDto request);

    string HashPassword(string password);

    bool VerifyPassword(string password, string passwordHash);
}
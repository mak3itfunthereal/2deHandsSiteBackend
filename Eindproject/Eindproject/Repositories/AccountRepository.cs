using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Repositories;

public class AccountRepository(ApplicationDbContext context)
    : IAccountRepository
{
    public async Task<User?> GetByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLower();

        return await context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(user =>
                user.Email.ToLower() == normalizedEmail);
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await context.Users
            .AsNoTracking()
            .Include(user => user.Profile)
            .SingleOrDefaultAsync(user => user.Id == id);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLower();

        return await context.Users
            .AnyAsync(user => user.Email.ToLower() == normalizedEmail);
    }

    public async Task<User> CreateAsync(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    public async Task UpdateAsync(User user)
    {
        context.Users.Update(user);
        await context.SaveChangesAsync();
    }

    public async Task UpsertProfileAsync(int userId, string? city, string? bio)
    {
        var profile = await context.UserProfiles
            .SingleOrDefaultAsync(p => p.UserId == userId);

        if (profile is null)
        {
            context.UserProfiles.Add(new UserProfile
            {
                UserId = userId,
                City = city,
                Bio = bio
            });
        }
        else
        {
            profile.City = city;
            profile.Bio = bio;
        }

        await context.SaveChangesAsync();
    }

    public Task<PasswordResetToken?> GetPasswordResetTokenAsync(string tokenHash)
    {
        return context.PasswordResetTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash);
    }

    public async Task AddPasswordResetTokenAsync(PasswordResetToken token)
    {
        context.PasswordResetTokens.Add(token);
        await context.SaveChangesAsync();
    }

    public Task<IdentityDocument?> GetIdentityDocumentAsync(int userId)
    {
        return context.IdentityDocuments
            .SingleOrDefaultAsync(document => document.UserId == userId);
    }

    public async Task SaveIdentityDocumentAsync(IdentityDocument document)
    {
        if (context.Entry(document).State == EntityState.Detached)
        {
            context.IdentityDocuments.Add(document);
        }

        await context.SaveChangesAsync();
    }

    public Task<List<PendingIdentityDocumentDto>> GetPendingIdentityDocumentsAsync()
    {
        return context.IdentityDocuments
            .AsNoTracking()
            .Where(document => document.Status == IdentityDocumentStatus.Pending)
            .Join(
                context.Users,
                document => document.UserId,
                user => user.Id,
                (document, user) => new PendingIdentityDocumentDto
                {
                    UserId = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    UploadedAt = document.UploadedAt
                })
            .OrderBy(pending => pending.UploadedAt)
            .ToListAsync();
    }

    public async Task CompletePasswordResetAsync(
        User user,
        PasswordResetToken token,
        string passwordHash)
    {
        user.PasswordHash = passwordHash;
        token.UsedAt = DateTime.UtcNow;

        context.Users.Update(user);
        context.PasswordResetTokens.Update(token);
        await context.SaveChangesAsync();
    }
}
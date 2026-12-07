using Microsoft.EntityFrameworkCore;
using Eindproject.Models;

namespace Eindproject.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Username).HasColumnName("username");
            entity.Property(user => user.Email).HasColumnName("email");
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash");
            entity.Property(user => user.IsVerified).HasColumnName("is_verified");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at");
            entity.Property(user => user.Role).HasColumnName("role");

            entity.HasOne(user => user.Profile)
                .WithOne(profile => profile.User)
                .HasForeignKey<UserProfile>(profile => profile.UserId);
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("user_profiles");
            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.UserId).HasColumnName("user_id");
            entity.Property(profile => profile.Bio).HasColumnName("bio");
            entity.Property(profile => profile.AvatarUrl).HasColumnName("avatar_url");
            entity.Property(profile => profile.City).HasColumnName("city");
            entity.Property(profile => profile.PostalCode).HasColumnName("postal_code");
            entity.Property(profile => profile.CountryCode).HasColumnName("country_code");
            entity.Property(profile => profile.RatingAverage)
                .HasColumnName("rating_average")
                .HasPrecision(3, 2);
            entity.Property(profile => profile.RatingCount).HasColumnName("rating_count");
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("password_reset_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.Id).HasColumnName("id");
            entity.Property(token => token.UserId).HasColumnName("user_id");
            entity.Property(token => token.TokenHash).HasColumnName("token_hash");
            entity.Property(token => token.ExpiresAt).HasColumnName("expires_at");
            entity.Property(token => token.UsedAt).HasColumnName("used_at");
            entity.HasIndex(token => token.TokenHash).IsUnique();
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Id).HasColumnName("id");
            entity.Property(category => category.ParentId).HasColumnName("parent_id");
            entity.Property(category => category.Name).HasColumnName("name");
            entity.Property(category => category.Slug).HasColumnName("slug");
        });
    }
}

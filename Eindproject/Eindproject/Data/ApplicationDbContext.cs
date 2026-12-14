using Microsoft.EntityFrameworkCore;
using Eindproject.Models;

namespace Eindproject.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<IdentityDocument> IdentityDocuments => Set<IdentityDocument>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Configurations.ReviewConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.ListingReportConfiguration());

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

        modelBuilder.Entity<IdentityDocument>(entity =>
        {
            entity.ToTable("identity_documents");
            entity.HasKey(document => document.UserId);
            entity.Property(document => document.UserId).HasColumnName("user_id");
            entity.Property(document => document.DocumentData).HasColumnName("document_data");
            entity.Property(document => document.ContentType)
                .HasColumnName("content_type")
                .HasMaxLength(32);
            entity.Property(document => document.Status)
                .HasColumnName("status")
                .HasMaxLength(20);
            entity.Property(document => document.UploadedAt).HasColumnName("uploaded_at");
            entity.Property(document => document.ReviewedAt).HasColumnName("reviewed_at");
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<IdentityDocument>(document => document.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasColumnName("id");
            entity.Property(listing => listing.SellerId).HasColumnName("seller_id");
            entity.Property(listing => listing.Status).HasColumnName("status").HasMaxLength(20);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasColumnName("id");
            entity.Property(order => order.ListingId).HasColumnName("listing_id");
            entity.Property(order => order.BuyerId).HasColumnName("buyer_id");
            entity.Property(order => order.Status).HasColumnName("status").HasMaxLength(20);
        });
    }
}

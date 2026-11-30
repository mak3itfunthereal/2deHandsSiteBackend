using Microsoft.EntityFrameworkCore;
using Eindproject.Models;

namespace Eindproject.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<ListingImage> ListingImages => Set<ListingImage>();

    public DbSet<Bid> Bids => Set<Bid>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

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
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.ParentId).HasColumnName("parent_id");
            entity.Property(c => c.Name).HasColumnName("name").HasMaxLength(100);
            entity.Property(c => c.Slug).HasColumnName("slug").HasMaxLength(100);

            entity.HasOne(c => c.Parent)
                .WithMany()
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.SellerId).HasColumnName("seller_id");
            entity.Property(l => l.CategoryId).HasColumnName("category_id");
            entity.Property(l => l.Title).HasColumnName("title").HasMaxLength(150);
            entity.Property(l => l.Description).HasColumnName("description");
            entity.Property(l => l.AskingPrice).HasColumnName("asking_price").HasPrecision(18, 2);
            entity.Property(l => l.MinBidPrice).HasColumnName("min_bid_price").HasPrecision(18, 2);
            entity.Property(l => l.AllowBidding).HasColumnName("allow_bidding");
            entity.Property(l => l.AllowDirectBuy).HasColumnName("allow_direct_buy");
            entity.Property(l => l.ItemCondition).HasColumnName("item_condition").HasMaxLength(20);
            entity.Property(l => l.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(l => l.CreatedAt).HasColumnName("created_at");
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(l => l.Seller)
                .WithMany()
                .HasForeignKey(l => l.SellerId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(l => l.Category)
                .WithMany(c => c.Listings)
                .HasForeignKey(l => l.CategoryId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.ToTable("listing_images");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.ListingId).HasColumnName("listing_id");
            entity.Property(i => i.ImageUrl).HasColumnName("image_url").HasMaxLength(500);
            entity.Property(i => i.DisplayOrder).HasColumnName("display_order");

            entity.HasOne(i => i.Listing)
                .WithMany(l => l.Images)
                .HasForeignKey(i => i.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.ToTable("bids");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Id).HasColumnName("id");
            entity.Property(b => b.ListingId).HasColumnName("listing_id");
            entity.Property(b => b.BidderId).HasColumnName("bidder_id");
            entity.Property(b => b.Amount).HasColumnName("amount").HasPrecision(18, 2);
            entity.Property(b => b.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(b => b.CreatedAt).HasColumnName("created_at");

            entity.HasOne(b => b.Listing)
                .WithMany(l => l.Bids)
                .HasForeignKey(b => b.ListingId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(b => b.Bidder)
                .WithMany()
                .HasForeignKey(b => b.BidderId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("user_profiles");
            entity.HasKey(p => p.UserId);
            entity.Property(p => p.UserId).HasColumnName("user_id").ValueGeneratedNever();
            entity.Property(p => p.Bio).HasColumnName("bio").HasMaxLength(500);
            entity.Property(p => p.AvatarUrl).HasColumnName("avatar_url").HasMaxLength(500);
            entity.Property(p => p.City).HasColumnName("city").HasMaxLength(100);
            entity.Property(p => p.PostalCode).HasColumnName("postal_code").HasMaxLength(20);
            entity.Property(p => p.CountryCode).HasColumnName("country_code").HasMaxLength(2);
            entity.Property(p => p.RatingAverage).HasColumnName("rating_average").HasPrecision(3, 2);
            entity.Property(p => p.RatingCount).HasColumnName("rating_count");

            entity.HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<UserProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

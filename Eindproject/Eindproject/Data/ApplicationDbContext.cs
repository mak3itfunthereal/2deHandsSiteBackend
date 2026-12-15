using Microsoft.EntityFrameworkCore;
using Eindproject.Models;

namespace Eindproject.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<ListingImage> ListingImages => Set<ListingImage>();

    public DbSet<Bid> Bids => Set<Bid>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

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

        modelBuilder.Entity<Listing>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasColumnName("id");
            entity.Property(listing => listing.SellerId).HasColumnName("seller_id");
            entity.Property(listing => listing.CategoryId).HasColumnName("category_id");
            entity.Property(listing => listing.Title).HasColumnName("title").HasMaxLength(150);
            entity.Property(listing => listing.Description).HasColumnName("description");
            entity.Property(listing => listing.AskingPrice).HasColumnName("asking_price").HasPrecision(10, 2);
            entity.Property(listing => listing.MinBidPrice).HasColumnName("min_bid_price").HasPrecision(10, 2);
            entity.Property(listing => listing.AllowBidding).HasColumnName("allow_bidding");
            entity.Property(listing => listing.AllowDirectBuy).HasColumnName("allow_direct_buy");
            entity.Property(listing => listing.ItemCondition).HasColumnName("item_condition").HasMaxLength(20);
            entity.Property(listing => listing.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(listing => listing.CreatedAt).HasColumnName("created_at");
            entity.Property(listing => listing.UpdatedAt).HasColumnName("updated_at");

            entity.HasOne(listing => listing.Seller)
                .WithMany()
                .HasForeignKey(listing => listing.SellerId);

            entity.HasOne(listing => listing.Category)
                .WithMany()
                .HasForeignKey(listing => listing.CategoryId);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.ToTable("listing_images");
            entity.HasKey(image => image.Id);
            entity.Property(image => image.Id).HasColumnName("id");
            entity.Property(image => image.ListingId).HasColumnName("listing_id");
            entity.Property(image => image.ImageUrl).HasColumnName("image_url").HasMaxLength(500);
            entity.Property(image => image.DisplayOrder).HasColumnName("display_order");

            entity.HasOne(image => image.Listing)
                .WithMany(listing => listing.Images)
                .HasForeignKey(image => image.ListingId);
        });

        modelBuilder.Entity<Bid>(entity =>
        {
            entity.ToTable("bids");
            entity.HasKey(bid => bid.Id);
            entity.Property(bid => bid.Id).HasColumnName("id");
            entity.Property(bid => bid.ListingId).HasColumnName("listing_id");
            entity.Property(bid => bid.BidderId).HasColumnName("bidder_id");
            entity.Property(bid => bid.Amount).HasColumnName("amount").HasPrecision(10, 2);
            entity.Property(bid => bid.Status).HasColumnName("status").HasMaxLength(20);
            entity.Property(bid => bid.CreatedAt).HasColumnName("created_at");

            entity.HasOne(bid => bid.Listing)
                .WithMany(listing => listing.Bids)
                .HasForeignKey(bid => bid.ListingId);

            entity.HasOne(bid => bid.Bidder)
                .WithMany()
                .HasForeignKey(bid => bid.BidderId);
        });

        modelBuilder.Entity<Favorite>(entity =>
        {
            entity.ToTable("favorites");
            entity.HasKey(favorite => new { favorite.UserId, favorite.ListingId });
            entity.Property(favorite => favorite.UserId).HasColumnName("user_id");
            entity.Property(favorite => favorite.ListingId).HasColumnName("listing_id");
            entity.Property(favorite => favorite.CreatedAt).HasColumnName("created_at");

            entity.HasOne(favorite => favorite.User)
                .WithMany()
                .HasForeignKey(favorite => favorite.UserId);

            entity.HasOne(favorite => favorite.Listing)
                .WithMany(listing => listing.Favorites)
                .HasForeignKey(favorite => favorite.ListingId);
        });
    }
}
